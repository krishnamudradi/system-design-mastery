# Day 49 — Mock Design: Payment Processing System (Stripe/PayPal)

> **TLDR**
> Payment systems are the canonical interview topic for correctness-first design. The hard parts — idempotency, double-spend prevention, append-only ledger, distributed saga, and reconciliation — are all tested. This full mock walkthrough includes a 45-minute timeline, design decisions with justifications, and a scoring rubric to self-assess.

---

## 45-Minute Mock Walkthrough

### Phase R — Requirements (Minutes 0–7)

**Clarifying questions and answers (assume these are given by the interviewer):**

| Question | Answer |
|----------|--------|
| What operations are in scope? | Charge (card/bank), refund, payout to merchant |
| Expected scale? | 10K transactions/second peak, 1M/day average |
| Consistency requirement? | Strong — no double charges, no lost payments |
| Availability target? | 99.99% (< 52 min/year downtime) |
| Regulatory scope? | PCI DSS Level 1 compliance required |
| Idempotency? | Client retries must be safe — exactly-once semantics |
| Fraud detection? | Hook exists; synchronous or async acceptable |

**Requirement table:**

```
┌──────────────────────────────────────────────────────────────────────┐
│ REQUIREMENT TABLE — Payment Processing System                        │
├─────────────────────┬────────────────────────────────────────────────┤
│ Functional          │                                                │
│  POST /charges      │ Charge a payment method                        │
│  POST /refunds      │ Refund a prior charge                          │
│  POST /payouts      │ Transfer funds to merchant bank account        │
│  GET  /charges/{id} │ Retrieve charge status and metadata            │
├─────────────────────┼────────────────────────────────────────────────┤
│ Non-Functional      │                                                │
│  Scale              │ 10K TPS peak, 1M charges/day                   │
│  Latency            │ Charge P99 < 3s (includes card network)        │
│  Availability       │ 99.99% uptime                                  │
│  Consistency        │ Strong — ACID per charge, no duplicates        │
│  Compliance         │ PCI DSS Level 1                                │
│  Idempotency        │ Exactly-once per idempotency key               │
├─────────────────────┼────────────────────────────────────────────────┤
│ Out of Scope        │ Checkout UI, subscription billing, FX rates    │
└─────────────────────┴────────────────────────────────────────────────┘
```

---

### Phase A — Architecture (Minutes 7–17)

```
Client SDK / Merchant API
         │ HTTPS + API Key
         ▼
  ┌─────────────────┐
  │   API Gateway   │  ← TLS termination, API key validation, rate limit
  └────────┬────────┘
           │ gRPC
           ▼
  ┌─────────────────┐      ┌──────────────────┐
  │  Payment API    │─────►│  Idempotency     │ ← Redis: idempotency key store
  │   Service       │      │  Service         │
  └────────┬────────┘      └──────────────────┘
           │
     ┌─────┴──────────────────────────┐
     ▼                                ▼
┌─────────────┐                ┌─────────────────┐
│  Card       │                │  Fraud Detection│ ← async hook (Kafka)
│  Processor  │                │  Service        │
│  (Stripe/   │                └─────────────────┘
│  Adyen PSP) │
└─────────────┘
     │ result
     ▼
┌─────────────┐      ┌────────────────────┐
│  Ledger DB  │      │  Outbox Publisher  │ ← Kafka: payment.completed
│ (Postgres   │      └────────────────────┘
│  append-    │
│  only)      │
└─────────────┘
     │
     ▼
┌───────────────────┐
│  Reconciliation   │ ← Nightly batch job
│  Worker           │
└───────────────────┘
```

---

### Phase N — Capacity Estimates (Minutes 17–22)

```
Peak write QPS   = 10,000 TPS
Avg write QPS    = 1M / 86,400 ≈ 12 TPS  (very low average, peaky)

Ledger record size:
  charge_id (16B) + merchant_id (16B) + amount (8B) + currency (3B)
  + status (1B) + idempotency_key (64B) + created_at (8B) ≈ 120 bytes

Storage/day  = 1M × 120 B = 120 MB/day
Storage/year = 120 MB × 365 ≈ 44 GB/year   ← trivial for Postgres

Idempotency key TTL: 24 hours per Stripe convention
Active idempotency keys in Redis:
  = 1M keys/day × 24h window × 120 bytes ≈ 120 MB  ← fits in one Redis instance

Card processor latency: 800ms–2s (external)
Internal latency budget: 3s P99 total - 2s PSP = 1s internal budget
```

---

### Phase C — Component Deep Dives (Minutes 22–38)

#### Deep Dive 1: Idempotency Keys

The core correctness guarantee. Without it, a network retry charges the customer twice.

**Protocol:**
1. Client generates a UUID v4 idempotency key per request and sends it in the `Idempotency-Key` header.
2. Payment API Service checks Redis: `GET idempotency:{key}`.
   - **Cache hit:** return the stored response immediately — do NOT re-process.
   - **Cache miss with no lock:** acquire a Redis `SET NX EX 30` lock (30-second processing window).
   - **Cache miss with lock held:** return HTTP 409 (request in flight, retry later).
3. After processing, store the full response in Redis: `SET idempotency:{key} {response} EX 86400`.

```csharp
public async Task<ChargeResponse> ChargeAsync(ChargeRequest request,
                                               string idempotencyKey,
                                               CancellationToken ct)
{
    var cacheKey = $"idempotency:{idempotencyKey}";

    // 1. Check for cached response
    var cached = await _redis.GetStringAsync(cacheKey, ct);
    if (cached is not null)
        return JsonSerializer.Deserialize<ChargeResponse>(cached)!;

    // 2. Acquire in-flight lock
    var lockKey = $"lock:{idempotencyKey}";
    bool acquired = await _redis.SetAsync(lockKey, "1",
                                           TimeSpan.FromSeconds(30),
                                           When.NotExists);
    if (!acquired)
        throw new ConflictException("Request in progress, retry after 30s.");

    try
    {
        // 3. Process the charge
        var response = await ProcessChargeInternalAsync(request, ct);

        // 4. Cache the response for 24 hours
        await _redis.SetStringAsync(cacheKey,
                                    JsonSerializer.Serialize(response),
                                    new DistributedCacheEntryOptions
                                    {
                                        AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(24)
                                    }, ct);
        return response;
    }
    finally
    {
        await _redis.DeleteAsync(lockKey, ct);
    }
}
```

---

#### Deep Dive 2: Append-Only Ledger

Financial systems must never UPDATE or DELETE ledger records. Every state change is a new row.

```sql
-- Append-only ledger: no UPDATE or DELETE permissions granted on this table
CREATE TABLE ledger_entries (
    entry_id        UUID         PRIMARY KEY DEFAULT gen_random_uuid(),
    charge_id       UUID         NOT NULL,
    merchant_id     UUID         NOT NULL,
    amount_cents    BIGINT       NOT NULL,            -- store in minor currency units
    currency        CHAR(3)      NOT NULL,
    entry_type      VARCHAR(20)  NOT NULL,            -- CHARGE, REFUND, PAYOUT, FEE
    status          VARCHAR(20)  NOT NULL,            -- PENDING, CAPTURED, FAILED
    idempotency_key VARCHAR(64)  NOT NULL UNIQUE,
    created_at      TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    metadata        JSONB
);

-- To "update" a charge status, INSERT a new row:
-- INSERT INTO ledger_entries (charge_id, entry_type, status, ...)
-- VALUES ({same charge_id}, 'CHARGE', 'CAPTURED', ...)

CREATE INDEX idx_ledger_charge_id   ON ledger_entries(charge_id);
CREATE INDEX idx_ledger_merchant_id ON ledger_entries(merchant_id, created_at);
```

**Balance computation:** `SELECT SUM(CASE WHEN entry_type='CHARGE' THEN amount_cents ELSE -amount_cents END) FROM ledger_entries WHERE merchant_id = ?`

---

#### Deep Dive 3: Saga for Distributed Transactions

A charge spans multiple services (payment API → PSP → ledger → fraud). Two-phase commit is too slow. Use a choreography-based saga.

```
Step 1: Payment API → INSERT ledger_entries (status=PENDING) + publish "payment.initiated"
Step 2: Fraud Service → consume event, score transaction, publish "fraud.approved" or "fraud.rejected"
Step 3: PSP Adapter → consume "fraud.approved", call card network, publish "charge.captured" or "charge.failed"
Step 4: Ledger Service → consume "charge.captured", INSERT new ledger_entries (status=CAPTURED)

Compensating transactions (rollback):
  On "charge.failed" → INSERT ledger_entries (status=FAILED) + notify merchant
  On "fraud.rejected" → INSERT ledger_entries (status=FRAUD_BLOCKED) + notify merchant
```

---

#### Deep Dive 4: Reconciliation Jobs

The PSP's view of settled transactions is the source of truth. A nightly job reconciles.

```
For each settlement file from PSP:
  For each settled charge in the file:
    Query ledger_entries WHERE charge_id = {id}
    If not found → ALERT (missing charge)
    If found but status != CAPTURED → ALERT (status mismatch)
    If amount differs → ALERT (amount discrepancy)

Discrepancy types and resolutions:
  Missing → open support ticket, manual investigation
  Status mismatch → trigger compensation saga
  Amount mismatch → create adjustment ledger entry + escalate to finance team
```

---

#### Deep Dive 5: PCI DSS Data Handling

PCI DSS Level 1 requires:

| Requirement | Implementation |
|-------------|---------------|
| Cardholder data never stored | Tokenise via PSP (Stripe token, not raw PAN) |
| Data in transit encrypted | TLS 1.2+ everywhere, certificate pinning in SDK |
| Data at rest encrypted | AES-256 for any stored payment metadata |
| Access control | Principle of least privilege; no developer access to production ledger |
| Audit logging | Immutable audit log for every ledger operation |
| Network segmentation | Payment services in isolated VPC subnet, no internet egress |

---

### Phase S — Scaling Discussion (Minutes 38–43)

| Bottleneck | At current scale | At 10× scale |
|-----------|-----------------|-------------|
| Write QPS (10K TPS) | Single Postgres primary handles 50K TPS with connection pooling | Shard by merchant_id |
| Idempotency Redis | 120 MB per day → single instance fine | Redis Cluster with 3 primaries |
| Fraud detection | Async Kafka consumer, scales with partitions | Add partitions, increase consumer group size |
| PSP adapter | External bottleneck — PSP enforces rate limits | Multiple PSP accounts + circuit breaker |

---

## Debrief + Scoring Rubric

| Dimension | Strong Hire | Hire | No Hire |
|-----------|------------|------|---------|
| Idempotency | Explains key + lock + cache + retry semantics | Names idempotency but not the full protocol | Misses entirely |
| Double-spend prevention | Idempotency + UNIQUE constraint on key | One mechanism only | None |
| Ledger design | Append-only, immutable, no DELETE | Append-only mentioned | Mutable ledger |
| Distributed transaction | Saga or 2PC with explicit compensating tx | Mentions saga | Ignores failures |
| Reconciliation | Nightly job, discrepancy types, escalation | Mentions reconciliation | Not mentioned |
| PCI DSS | Tokenisation + encryption + segmentation | Tokenisation only | Not mentioned |
| Fraud hook | Async to avoid adding latency to critical path | Sync hook | Not mentioned |

---

## Cross-References

- Day 44: Requirements clarification — PCI DSS is a classic compliance constraint to ask about.
- Day 45: Estimation — payment systems have low volume but extreme correctness requirements.
- Day 47: Deep dive strategies — idempotency and the saga pattern are the deep-dive focus.
- Day 48: Trade-off articulation — sync vs async fraud detection is the key trade-off.

---

## Interview Checklist

- [ ] Ask about idempotency requirements before starting the design.
- [ ] Design idempotency keys with: client generates UUID, server checks cache before processing.
- [ ] Use an append-only ledger — never UPDATE or DELETE financial records.
- [ ] Choose saga over two-phase commit and justify with latency reasoning.
- [ ] Include a reconciliation job — interviewers at fintech companies always ask about this.
- [ ] Name PCI DSS Level 1 and describe tokenisation as the primary mitigation.
- [ ] Place fraud detection on an async path so it does not add to P99 charge latency.
- [ ] Name the double-spend prevention mechanism: idempotency key + UNIQUE database constraint.
- [ ] Walk through at least one failure scenario and its compensating transaction.
- [ ] State that amounts are stored in minor currency units (cents) to avoid floating-point errors.
