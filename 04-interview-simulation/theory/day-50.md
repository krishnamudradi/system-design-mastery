# Day 50 — Mock Design: Notification Service (Push/Email/SMS)

> **TLDR**
> A notification service is a fan-out and delivery reliability problem at its core. The key challenges are multi-channel routing, fan-out to 100M users without creating a synchronous bottleneck, delivery tracking, retry with backoff, and ensuring marketing messages never block transactional alerts. This full mock includes all five phases and a scoring rubric.

---

## 45-Minute Mock Walkthrough

### Phase R — Requirements (Minutes 0–7)

**Clarifying questions and answers:**

| Question | Answer |
|----------|--------|
| What channels are needed? | Push (iOS/Android), Email, SMS, In-App |
| Who triggers notifications? | Internal services (order placed, payment failed), marketing campaigns |
| Scale? | 500M registered users, 100M DAU; campaigns up to 100M recipients |
| Latency for transactional alerts? | Transactional: P99 < 5s delivered; Marketing: < 30 min for full fan-out |
| Delivery tracking needed? | Yes: sent, delivered, failed per message per channel |
| Unsubscribe required? | Yes — CAN-SPAM, GDPR compliance |
| Rate limiting? | Yes — max 5 push notifications per user per hour |

**Requirement table:**

```
┌──────────────────────────────────────────────────────────────────────┐
│ REQUIREMENT TABLE — Notification Service                             │
├─────────────────────┬────────────────────────────────────────────────┤
│ Functional          │                                                │
│  Send notification  │ Route to correct channel(s) per user prefs    │
│  Template rendering │ Personalise message with user/event data       │
│  Delivery tracking  │ Track sent/delivered/failed per message        │
│  Unsubscribe        │ Per-channel opt-out, persisted permanently     │
│  Rate limiting      │ Max N notifications per user per window        │
├─────────────────────┼────────────────────────────────────────────────┤
│ Non-Functional      │                                                │
│  Scale              │ 100M campaign fan-out within 30 minutes        │
│  Transactional SLA  │ P99 delivered < 5s                             │
│  Availability       │ 99.9% (transactional channel must be HA)       │
│  Idempotency        │ At-least-once delivery; dedup at channel layer  │
├─────────────────────┼────────────────────────────────────────────────┤
│ Out of Scope        │ Notification UI inbox, A/B test campaigns      │
└─────────────────────┴────────────────────────────────────────────────┘
```

---

### Phase A — Architecture (Minutes 7–17)

```
Internal Services           Marketing Platform
 (Order, Payment)                (CRM)
        │                           │
        └─────────────┬─────────────┘
                      │ gRPC / REST
                      ▼
             ┌─────────────────┐
             │  Notification   │ ← Accepts send requests, validates,
             │  API Service    │   enriches with template
             └────────┬────────┘
                      │
                      ▼
             ┌─────────────────┐      ┌──────────────────────┐
             │  Priority Queue │      │  User Preference     │
             │  (Kafka)        │      │  Service             │
             │  transactional  │      │  (opted-in channels, │
             │  marketing      │      │   rate limit state)  │
             └────┬────────────┘      └──────────────────────┘
                  │
       ┌──────────┼────────────────┐
       ▼          ▼                ▼
┌──────────┐ ┌─────────┐   ┌──────────────┐
│  Push    │ │  Email  │   │    SMS       │
│  Worker  │ │  Worker │   │    Worker    │
│(FCM/APNs)│ │(SES/SG) │   │(Twilio/SNS) │
└────┬─────┘ └────┬────┘   └───────┬──────┘
     │             │                │
     └─────────────┴────────────────┘
                   │ status callbacks
                   ▼
         ┌─────────────────────┐
         │  Delivery Tracking  │
         │  Store (Cassandra)  │
         └─────────────────────┘
```

**Why Kafka with two topics (transactional / marketing)?**
Transactional messages (payment failed, OTP) must never be starved by a campaign sending 100M messages. Separate topics with separate consumer groups and priority scheduling ensure this.

---

### Phase N — Capacity Estimates (Minutes 17–22)

```
Campaign fan-out:
  100M users × 1 notification = 100M messages in 30 min
  = 100M / 1,800s ≈ 55,600 messages/second peak write to queue

Push delivery:
  55,600 msg/s × average payload 1 KB = 55 MB/s to FCM/APNs
  → FCM supports ~100K req/s per API key; need multiple keys

Delivery tracking writes:
  Each message → 3 status updates (sent, delivered, failed)
  = 100M × 3 = 300M writes per campaign
  = 300M / 1,800s ≈ 167K writes/s → Cassandra (LSM tree, append-heavy)

User preference store:
  500M users × 200 bytes per preference record = 100 GB
  → Fits in a mid-size relational DB or Redis Hash (key = user_id)

Rate limit state (Redis):
  Sliding window per user per channel: 500M users × 4 channels × 16 bytes = 32 GB Redis
  → Use Redis Cluster with 6 nodes × 8 GB = 48 GB (with headroom)
```

---

### Phase C — Component Deep Dives (Minutes 22–38)

#### Deep Dive 1: Multi-Channel Fan-Out Architecture

The notification API service does NOT directly call FCM, SES, and Twilio. It publishes one event per recipient to Kafka; channel-specific workers consume independently.

**Why this decouples the problems:**
- FCM and APNs have different rate limits and failure modes.
- Email delivery may take 5 seconds (SMTP); that must not block push (< 1s).
- Workers can be scaled independently per channel.

**Worker design (Push as example):**

```csharp
public class PushNotificationWorker : BackgroundService
{
    // Consumes from Kafka topic "notifications.push"
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        await foreach (var message in _consumer.ReadAllAsync(ct))
        {
            await ProcessWithRetryAsync(message, ct);
        }
    }

    private async Task ProcessWithRetryAsync(PushMessage msg,
                                              CancellationToken ct)
    {
        // 1. Check user preference and rate limit
        if (!await _preferenceService.IsOptedInAsync(msg.UserId, Channel.Push, ct))
        {
            await _tracker.RecordAsync(msg.MessageId, DeliveryStatus.Suppressed, ct);
            return;
        }

        if (!await _rateLimiter.AllowAsync(msg.UserId, Channel.Push, ct))
        {
            await _tracker.RecordAsync(msg.MessageId, DeliveryStatus.RateLimited, ct);
            return;
        }

        // 2. Render template (merge user data into template)
        var rendered = await _templateEngine.RenderAsync(msg.TemplateId,
                                                          msg.TemplateData, ct);

        // 3. Send via FCM/APNs with exponential backoff retry
        await _fcmClient.SendWithRetryAsync(
            deviceToken: msg.DeviceToken,
            payload:     rendered,
            maxRetries:  3,
            backoff:     ExponentialBackoff.Default, // 1s, 2s, 4s
            ct:          ct);

        await _tracker.RecordAsync(msg.MessageId, DeliveryStatus.Sent, ct);
    }
}
```

---

#### Deep Dive 2: Delivery Tracking Schema

```sql
-- Cassandra-style wide row (primary key design for write/read patterns)
-- Partition key: message_id (unique per send request)
-- Clustering key: event_time (for ordering within a message)

CREATE TABLE delivery_events (
    message_id   UUID,
    event_time   TIMESTAMP,
    user_id      UUID,
    channel      TEXT,        -- PUSH, EMAIL, SMS, IN_APP
    status       TEXT,        -- SENT, DELIVERED, FAILED, SUPPRESSED, RATE_LIMITED
    provider_ref TEXT,        -- FCM message ID, SES message ID, Twilio SID
    error_code   TEXT,        -- null if successful
    PRIMARY KEY (message_id, event_time)
) WITH CLUSTERING ORDER BY (event_time ASC);

-- Query: "Show all events for message 123-abc"
-- SELECT * FROM delivery_events WHERE message_id = 123-abc;
```

**Delivery rate computation (analytics query):**
```
SELECT status, COUNT(*) FROM delivery_events
WHERE message_id IN ({campaign_message_ids})
GROUP BY status;
```

---

#### Deep Dive 3: Rate Limiting Per User

Use a Redis sliding window counter per (user_id, channel) pair.

```csharp
public async Task<bool> AllowAsync(Guid userId, Channel channel,
                                    CancellationToken ct)
{
    var key      = $"ratelimit:{userId}:{channel}";
    var now      = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    var windowSz = 3600;  // 1 hour
    var maxCount = 5;     // max 5 push notifications per hour

    // Sliding window using Redis ZSET
    // ZADD: add current timestamp as both score and member
    // ZREMRANGEBYSCORE: remove entries older than window
    // ZCARD: count entries in window
    var script = @"
        redis.call('ZADD', KEYS[1], ARGV[1], ARGV[1])
        redis.call('ZREMRANGEBYSCORE', KEYS[1], 0, ARGV[2])
        redis.call('EXPIRE', KEYS[1], ARGV[3])
        return redis.call('ZCARD', KEYS[1])";

    var count = (long)await _redis.ScriptEvaluateAsync(script,
        keys:   new RedisKey[] { key },
        values: new RedisValue[] { now, now - windowSz, windowSz });

    return count <= maxCount;
}
```

---

#### Deep Dive 4: Retry with Exponential Backoff and Dead-Letter Queue

```
Attempt 1: send immediately
Attempt 2: wait 2^1 = 2s  + jitter (0–1s)
Attempt 3: wait 2^2 = 4s  + jitter
Attempt 4: wait 2^3 = 8s  + jitter
After 4 failures: publish to DLQ topic "notifications.dlq"

DLQ processor (runs every 15 min):
  - Log failure with full context
  - Alert on-call if DLQ depth exceeds threshold
  - Optionally retry after manual inspection
```

---

#### Deep Dive 5: Priority Queues — Transactional vs Marketing

| Property | Transactional topic | Marketing topic |
|---------|--------------------|--------------------|
| Kafka partition count | 50 (low latency) | 200 (high throughput) |
| Consumer group replicas | 10 per channel | 50 per channel |
| Max consumer lag allowed | 1s | 5 minutes |
| Alert threshold on lag | 2s | 10 minutes |
| Priority scheduling | Pre-empts marketing | Yields to transactional |

The API service sets the Kafka topic based on notification priority:
- Payment failure, OTP, password reset → `notifications.transactional`
- Marketing campaign, weekly digest → `notifications.marketing`

---

### Phase S — Scaling Discussion (Minutes 38–43)

| Bottleneck | Resolution |
|-----------|-----------|
| FCM rate limit (100K req/s per key) | Multiple FCM server keys + round-robin |
| Delivery tracking at 167K writes/s | Cassandra cluster (6 nodes, RF=3) |
| Template rendering CPU | Stateless renderer — horizontal scale |
| User preference read (500M users) | Redis hash + Postgres as source of truth |
| Queue consumer lag at campaign start | Pre-warm consumer fleet before campaign launch |

---

## Debrief + Scoring Rubric

| Dimension | Strong Hire | Hire | No Hire |
|-----------|------------|------|---------|
| Multi-channel architecture | Separate workers + Kafka fan-out | Mentions multi-channel | Single synchronous call chain |
| Priority queues | Separate transactional/marketing topics | Mentions priority | Single queue |
| Delivery tracking | Cassandra, schema, status types | "Store in a DB" | Not mentioned |
| Rate limiting | Sliding window Redis ZSET | Fixed window counter | Not mentioned |
| Retry / DLQ | Exponential backoff + DLQ | Retry mentioned | No retry logic |
| Unsubscribe | Checked in worker before send; compliant | Mentioned | Not addressed |

---

## Cross-References

- Day 43: RANCS framework — apply the full 45-min structure.
- Day 45: Estimation — fan-out rate calculation is the key estimate here.
- Day 47: Deep dive strategies — priority queues and delivery tracking are the deep-dive targets.
- Day 48: Trade-off articulation — sync vs async delivery, transactional vs marketing trade-off.

---

## Interview Checklist

- [ ] Separate transactional and marketing notifications into different Kafka topics.
- [ ] Design channel-specific workers — never one worker calling all channels.
- [ ] Implement rate limiting using a Redis sliding window per (user, channel).
- [ ] Track delivery status (sent/delivered/failed) in a write-optimised store (Cassandra).
- [ ] Implement exponential backoff with jitter and a dead-letter queue.
- [ ] Check user opt-in preferences before sending on any channel.
- [ ] Estimate fan-out rate (100M / 1800s ≈ 55K msg/s) and size Kafka accordingly.
- [ ] Mention CAN-SPAM / GDPR compliance for unsubscribe handling.
- [ ] Use async delivery so API returns 202 Accepted immediately.
- [ ] Scale channel workers independently based on per-channel SLA.
