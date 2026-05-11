# Day 18 — Rate Limiting Algorithms

## Key Concepts

### Why Rate Limiting?
- Protect services from abuse and DoS
- Ensure fair resource allocation
- Prevent cascading failures
- Control costs (API calls to paid services)

### Token Bucket Algorithm

```
Bucket capacity: 10 tokens
Refill rate: 2 tokens/second

Request arrives → has tokens? → YES: consume 1, allow
                              → NO: reject (429)

Time 0s: [10 tokens] → 3 requests → [7 tokens]
Time 1s: refill → [9 tokens] → 5 requests → [4 tokens]
```

**Properties:**
- Allows bursts up to bucket capacity
- Smooth rate over time (refill rate)
- Simple to implement
- Used by: AWS, Stripe

### Leaky Bucket Algorithm

```
Queue (bucket): holds requests
Leak rate: 5 requests/second (constant output)

Incoming: variable rate
Outgoing: constant rate (5 req/s)
Full bucket: reject incoming
```

**Properties:**
- Smooths bursty traffic
- No bursts allowed at output
- Good for: rate-smoothing (not bursty APIs)

### Fixed Window Counter

```
Window: 60 seconds
Limit: 100 requests per window

|---window 1---|---window 2---|
0s            60s           120s

Counter resets at window boundary
```

**Problem:** Boundary spike — send 100 at :59s and 100 at :61s = 200 requests in 2 seconds.

### Sliding Window Log

```
Store timestamp of every request in sorted set
On request: remove timestamps older than window
Count remaining: if < limit → allow, add timestamp
```

**Properties:**
- Accurate, no boundary spike
- Memory: O(requests per window) per user
- Redis sorted set: `ZADD user:123 {timestamp} {requestId}`

### Sliding Window Counter (Approximate)

```
Approximate sliding window using two fixed windows:
current_count = (prev_window_count × (1 - elapsed/window)) + curr_window_count
```

**Properties:**
- O(1) memory per user (just two counters)
- ~1% error vs exact sliding window
- Cloudflare uses this

### Distributed Rate Limiting

Challenge: Rate limit across multiple API server instances.

**Solutions:**
1. **Redis centralized counter**: All instances increment same Redis key
   - `INCR user:123:minute:202401011200` with TTL
   - Risk: Redis SPOF, latency per request
2. **Local + sync**: Each instance allows N/K requests locally, sync periodically
   - Trade: some over-allowance possible
3. **Sticky routing**: Route user to same instance (IP hash)
   - Trade: uneven distribution

## Trade-offs

| Algorithm | Memory | Burst | Accuracy | Complexity |
|-----------|--------|-------|----------|------------|
| Token Bucket | Low | Allowed | Good | Low |
| Leaky Bucket | Low | Smoothed | Good | Low |
| Fixed Window | Very low | Boundary spike | Poor | Very low |
| Sliding Window Log | High | Accurate | Exact | Medium |
| Sliding Window Counter | Very low | Approximate | ~1% error | Low |

## Real-World Examples

- **Stripe**: Token bucket, per-API-key limits, 429 with Retry-After
- **GitHub API**: 5,000 req/hour for authenticated, 60 for anonymous
- **Cloudflare**: Sliding window counter for DDoS mitigation at scale
- **AWS API Gateway**: Token bucket at edge

## FAANG Interview Tips

- Token bucket is the standard answer — allows bursts, smooth refill
- Sliding window log is exact but memory-intensive (use only when accuracy is critical)
- Distributed: Redis is the answer (INCR with EXPIRE) — mention it's a soft dependency
- Mention rate limiting at multiple levels: IP, API key, user, endpoint

## Practice Questions

1. Implement a token bucket rate limiter in pseudocode.
2. What is the boundary spike problem with fixed window rate limiting? How does sliding window solve it?
3. Design a distributed rate limiter for 100K QPS across 50 API servers.
4. How do you rate limit different user tiers (free: 100/hour, paid: 10,000/hour)?
5. A user is sending 1,000 requests/minute. Your limit is 100/minute. How do you respond and what do you log?
