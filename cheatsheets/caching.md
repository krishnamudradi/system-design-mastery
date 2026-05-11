# Caching Cheatsheet

## Cache Strategies

| Strategy | How It Works | Pros | Cons | Use When |
|----------|-------------|------|------|----------|
| **Cache-Aside (Lazy)** | App checks cache first; on miss, reads DB and populates cache | Simple, only caches what's needed | Cache miss = extra latency; stale data risk | Most common — read-heavy workloads |
| **Read-Through** | Cache sits in front of DB; on miss, cache fetches from DB | App only talks to cache | Cache provider must support it | ORM-based apps |
| **Write-Through** | Every write goes to cache AND DB synchronously | Cache always fresh | Write latency higher; writes data that may never be read | When reads immediately follow writes |
| **Write-Behind (Write-Back)** | Write to cache; async flush to DB | Very fast writes | Data loss risk if cache fails before flush | High write throughput, tolerate data loss |
| **Refresh-Ahead** | Proactively refresh cache before expiry | Eliminates miss latency | May cache stale data if access pattern changes | Predictable, popular data |

## Common Caching Problems

### Cache Stampede (Thundering Herd)
**Problem:** Cache expires; thousands of requests simultaneously hit DB.

**Solutions:**
1. **Probabilistic early expiry** — randomly expire before TTL with probability
2. **Mutex/lock** — first miss acquires lock, others wait
3. **Background refresh** — refresh cache before TTL expires
4. **Stale-while-revalidate** — serve stale while refreshing async

### Cache Penetration
**Problem:** Requests for non-existent keys bypass cache, hammering DB.

**Solutions:**
1. Cache null values with short TTL (e.g., 5 min)
2. **Bloom filter** — reject requests for known non-existent keys before cache lookup

### Cache Avalanche
**Problem:** Many cache keys expire simultaneously, causing DB overload.

**Solutions:**
1. Add **random jitter** to TTL values (±10–20%)
2. **Tiered caching** — L1 in-process, L2 Redis, L3 DB
3. **Circuit breaker** on cache reads

### Hot Key Problem
**Problem:** One cache key gets millions of hits/second (celebrity post, popular product).

**Solutions:**
1. **Local replication** — copy hot key to multiple cache nodes
2. **Read replicas** — shard the key across replicas
3. **In-process cache** — L1 cache per service instance for hottest keys

## Redis Data Structures Reference

| Structure | Commands | Use Case |
|-----------|----------|----------|
| String | GET, SET, INCR | Counter, session token, feature flag |
| Hash | HGET, HSET | User profile, product attributes |
| List | LPUSH, RPOP, LRANGE | Task queue, timeline |
| Set | SADD, SMEMBERS, SINTER | Unique visitors, tags, mutual friends |
| Sorted Set | ZADD, ZRANGE, ZRANK | Leaderboard, rate limiting sliding window |
| Bitmap | SETBIT, GETBIT, BITCOUNT | Daily active users, feature flags |
| HyperLogLog | PFADD, PFCOUNT | Approximate unique count (low memory) |

## Cache Sizing (80/20 Rule)

```
20% of data = 80% of traffic (Pareto principle)
Cache size = hot_data × record_size
           = 0.20 × total_records × avg_record_size

Example: 100M users × 1KB = 100GB total
         Cache = 0.20 × 100GB = 20GB RAM
```

## Cache Invalidation Strategies

| Strategy | How | Use When |
|----------|-----|----------|
| **TTL-based** | Key expires after N seconds | Data has natural staleness tolerance |
| **Event-driven** | Write path invalidates cache | Strong consistency needed |
| **Version-based** | Cache key includes version | Atomic cache + DB updates |
| **Write-through** | Write path always updates cache | Read-heavy after writes |
