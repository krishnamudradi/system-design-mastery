# Day 46 — High-Level Design Approach

> **TLDR**
> The high-level diagram is the centerpiece of every system design interview. Start with the 5-component skeleton, identify the hard part within 10 minutes, know when to choose sync vs async communication, and avoid the two anti-patterns that most commonly derail senior candidates — over-engineering on day 1 and forgetting the DB schema entirely.

---

## Key Concepts

### The 5-Component Skeleton

Always begin with this standard skeleton before adding any complexity. Every distributed system is a specialisation of it.

```
┌──────────────────────────────────────────────────────────────────┐
│                         CLIENTS                                  │
│              (Web Browser / Mobile App / Third-party)            │
└───────────────────────────┬──────────────────────────────────────┘
                            │ HTTPS / WSS
                            ▼
┌──────────────────────────────────────────────────────────────────┐
│                       API GATEWAY                                │
│       (Auth, Rate Limiting, TLS Termination, Routing)            │
└─────┬──────────────────┬──────────────────────────┬─────────────┘
      │ REST/gRPC        │ REST/gRPC                 │ REST/gRPC
      ▼                  ▼                           ▼
┌──────────┐    ┌─────────────────┐       ┌────────────────────┐
│ Service A│    │   Service B      │       │    Service C        │
│(Write)   │    │  (Read/Query)   │       │  (Async Worker)    │
└────┬─────┘    └────────┬────────┘       └─────────┬──────────┘
     │                   │                           │
     ▼ Write             ▼ Read                      ▼ Consume
┌──────────┐    ┌──────────────┐       ┌─────────────────────┐
│ Primary  │    │  Read        │       │   Message Queue /   │
│  DB      │──► │  Replica(s)  │       │   Event Stream      │
└──────────┘    └──────────────┘       └─────────────────────┘
     │                                         ▲
     └────────────────────────────────────────►│ Publish
                                               │
┌──────────────────────────────────────────────────────────────────┐
│                           CDN                                    │
│            (Static Assets, API Cache, Edge Compute)              │
└──────────────────────────────────────────────────────────────────┘
```

**Label every arrow.** "REST", "gRPC", "Kafka topic: user-events", "S3 presigned URL" — not just lines.

---

### The 5 Components Explained

| Component | Responsibility | Common choices |
|-----------|---------------|----------------|
| **Clients** | Initiate requests, render responses | Web (SPA/SSR), iOS, Android, CLI |
| **API Gateway** | Single entry point, auth, rate limit, routing | AWS API GW, Kong, Nginx, Envoy |
| **Services** | Business logic, coordination | ASP.NET Core, Go, Node.js microservices |
| **Data Stores** | Persistence, retrieval | PostgreSQL, Cassandra, Redis, S3, Elasticsearch |
| **CDN / Queue** | Edge caching or async decoupling | CloudFront, Kafka, RabbitMQ, SQS |

You do not need every component in every design. A simple CRUD API does not need a message queue. But knowing the skeleton means you know what you are deliberately omitting.

---

### Identifying the "Hard Part" Early

State the hardest sub-problem within the first 15 minutes. This signals senior-level pattern recognition.

**Common "hard parts" by system type:**

| System | The hard part |
|--------|--------------|
| Social feed | Fan-out on write vs fan-out on read at 10M followers |
| URL shortener | Redirect P99 < 10ms globally with consistent short-code generation |
| Payment system | Idempotency and double-spend prevention across distributed services |
| Chat / messaging | Exactly-once delivery + ordering guarantees at 1M concurrent connections |
| Search | Near-real-time index updates at 100K writes/s |
| File storage | Chunked upload + deduplication + conflict resolution |
| Notification service | Fan-out to 100M users within 30 seconds |

Once named, say: "I want to make sure I come back to this. Let me first sketch the overall architecture, then we'll deep-dive the fan-out problem."

---

### When to Use Sync vs Async

This is one of the most common trade-off questions in interviews.

| Criterion | Use Synchronous | Use Asynchronous |
|-----------|----------------|-----------------|
| User needs an immediate response | Yes | No |
| Operation is fast (< 100ms) | Yes | No |
| Downstream can be slow/unavailable | No | Yes |
| Work can be batched or deferred | No | Yes |
| At-least-once delivery is acceptable | Either | Yes (queues) |
| Ordering of operations matters strictly | Either | Use ordered queue |
| Multiple consumers need the same event | No | Yes (Pub/Sub) |

**Rule of thumb:** if the user must wait for the result, it is synchronous. If you can show a spinner or "processing…" screen, it is a candidate for async.

---

### How to Present a Diagram Verbally

Interviewers do not just evaluate your diagram — they evaluate your ability to walk through it clearly.

**Verbal walkthrough template:**

```
1. "A client sends a POST /shorten request over HTTPS..."
2. "...which hits the API Gateway. The gateway validates the JWT
    and applies rate limiting at 100 req/s per user..."
3. "...the request is forwarded via REST to the Write Service..."
4. "...the Write Service generates a unique short code using
    base62 encoding of a distributed counter (Snowflake ID)..."
5. "...and writes the mapping to the primary PostgreSQL instance.
    The write is synchronous because we need to return the short
    code immediately..."
6. "...the short code is also cached in Redis with a 24h TTL..."
7. "On the read path, a GET /{code} request arrives at the
    API Gateway, routes to the Read Service, which checks Redis
    first. On a hit, we return a 301 redirect in < 5ms.
    On a miss, we fall back to the Postgres replica..."
```

This technique demonstrates you understand data flow, not just components.

---

### Anti-Pattern 1 — Over-Engineering Day 1

**What it looks like:**
- Adding a Kubernetes cluster before justifying it.
- Proposing Kafka for 100 writes/second.
- Introducing 8 microservices for a 3-feature scope.
- Designing multi-region active-active before validating single-region works.

**Why it fails:**
The interviewer is testing your ability to match solution complexity to problem complexity. Over-engineering signals you reach for patterns without understanding their cost.

**Fix:** Start with the simplest architecture that meets the stated NFRs. Only add complexity when you can point to a specific constraint that demands it.

```
NFR: 1K writes/s → PostgreSQL is fine (handles 10K+ writes/s with proper indexing)
NFR: 100K writes/s → Now you need sharding or a write-optimised store (Cassandra)
NFR: 1M writes/s → Now Kafka for buffering + LSM-tree store
```

---

### Anti-Pattern 2 — Ignoring the DB Schema

**What it looks like:**
Saying "we'll store this in a database" without specifying:
- Table or document structure.
- Primary key and partition key.
- Indexes for common query patterns.
- Estimated row count or document size.

**Why it fails:**
The database schema is where most real-world system design problems actually live. Not specifying the schema is a strong signal that you have not designed production systems.

**Minimum viable schema comment in an interview:**

```sql
-- URL shortener — urls table
CREATE TABLE urls (
    short_code   CHAR(7)       PRIMARY KEY,    -- partition key
    long_url     VARCHAR(2048) NOT NULL,
    created_by   BIGINT        NOT NULL,       -- user_id FK
    created_at   TIMESTAMPTZ   NOT NULL DEFAULT NOW(),
    expires_at   TIMESTAMPTZ,                  -- nullable = never expires
    click_count  BIGINT        NOT NULL DEFAULT 0  -- approximate, updated async
);

CREATE INDEX idx_urls_created_by ON urls(created_by);
-- Justification: "list all URLs by user" is a common query pattern
```

---

## C# Context — Representing the Skeleton in Code

```csharp
// API Gateway concern: auth + rate limiting as middleware pipeline
// (Mirrors the API Gateway box in the diagram)
var app = builder.Build();

app.UseMiddleware<JwtAuthenticationMiddleware>();
app.UseMiddleware<RateLimitingMiddleware>();        // 100 req/s per user
app.UseRouting();
app.MapControllers();

// Write Service: synchronous because client awaits the short code
[HttpPost("/shorten")]
public async Task<IActionResult> Shorten(
    [FromBody] ShortenRequest request,
    CancellationToken ct)
{
    var code = await _codeGenerator.GenerateAsync(ct);         // Phase C detail
    await _repository.SaveAsync(code, request.LongUrl, ct);   // Sync DB write
    await _cache.SetAsync(code, request.LongUrl,               // Warm cache on write
                          TimeSpan.FromHours(24), ct);
    return Ok(new { shortUrl = $"https://shr.t/{code}" });
}

// Read Service: cache-aside pattern mirrors the diagram's Redis + replica path
[HttpGet("/{code}")]
public async Task<IActionResult> Resolve(string code, CancellationToken ct)
{
    if (await _cache.TryGetAsync(code, out var longUrl))
        return RedirectPermanent(longUrl);                     // 301, cached

    longUrl = await _repository.FindAsync(code, ct);          // Replica read
    if (longUrl is null) return NotFound();

    await _cache.SetAsync(code, longUrl, TimeSpan.FromHours(24), ct);
    return RedirectPermanent(longUrl);
}
```

---

## Trade-offs

| Decision | Pros | Cons |
|----------|------|------|
| Monolith first | Simple, fast to deploy | Hard to scale individual components |
| Microservices first | Independent scaling | Distributed systems complexity from day 1 |
| Fan-out on write | Fast reads | Write amplification at high follower counts |
| Fan-out on read | Simple writes | Slow timeline assembly for users with many followees |
| Sync DB write | Immediate consistency | Write latency exposed to user |
| Async DB write (queue) | Low latency for user | Risk of data loss on consumer failure |

---

## Cross-References

- Day 1: Client-server model — clients and API gateway in detail.
- Day 3: Database selection — which data store to put in the data stores box.
- Day 43: RANCS framework — architecture is Phase A.
- Day 44: Requirements clarification — constraints that drive sync/async choice.
- Day 45: Estimation — numbers that justify or rule out components.
- Day 47: Deep dive strategies — Phase C, where you zoom into one box.

---

## Practice Questions

1. Draw the 5-component skeleton for a URL shortener and label every arrow.
2. When would you choose fan-out on read over fan-out on write? Give the numeric threshold.
3. A system receives 500 writes/second. Should the write path be sync or async? Justify.
4. An interviewer asks "what's the hard part of designing a distributed rate limiter?" Answer in 2 sentences.
5. Write the minimal DB schema (3 tables) for a ride-sharing system and justify each index.

---

## Interview Checklist

- [ ] Draw the 5-component skeleton before adding any services.
- [ ] Label every arrow with a protocol or mechanism.
- [ ] State the "hard part" explicitly within the first 15 minutes.
- [ ] Justify sync vs async for every major operation.
- [ ] Present the diagram verbally using the data-flow walkthrough template.
- [ ] Avoid over-engineering — match complexity to stated NFRs.
- [ ] Include at least a minimal DB schema for the primary entity.
- [ ] Name the partition key and at least one index for each table.
- [ ] Start simple; evolve the design when the interviewer introduces constraints.
- [ ] Cross-reference your diagram back to the requirement table throughout.
- [ ] End the architecture phase with "Does this address the scope we agreed on?"
