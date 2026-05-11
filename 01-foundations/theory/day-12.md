# Day 12 — Redis, Memcached & Cache Invalidation Deep Dive

## Key Concepts

### Redis vs Memcached

| Aspect | Redis | Memcached |
|--------|-------|-----------|
| **Data types** | Strings, Lists, Sets, Hashes, Sorted Sets, Bitmaps, HLL, Streams | Strings only |
| **Persistence** | RDB snapshots + AOF log | None |
| **Replication** | Master-replica, Sentinel, Cluster | No native replication |
| **Pub/Sub** | Yes | No |
| **Lua scripting** | Yes | No |
| **Transactions** | MULTI/EXEC (not true transactions) | No |
| **Memory efficiency** | Slightly less efficient | More memory-efficient |
| **Threading** | Single-threaded command processing | Multi-threaded |
| **Best for** | Feature-rich cache, session store, queues, leaderboards | Simple KV cache, multi-threaded access |

### Redis Data Structure Use Cases

| Structure | Commands | System Design Use Case |
|-----------|----------|----------------------|
| **String** | GET/SET/INCR | Rate limiting counter, session token |
| **Hash** | HGET/HSET | User profile: `HGET user:123 email` |
| **List** | LPUSH/RPOP | Message queue, activity timeline |
| **Set** | SADD/SMEMBERS | Unique visitors, follow/follower tracking |
| **Sorted Set** | ZADD/ZRANGE | Leaderboard `ZADD scores 1500 user:123`, sliding window rate limiter |
| **Bitmap** | SETBIT/BITCOUNT | Daily active users: `SETBIT dau:20240101 userId 1` |
| **HyperLogLog** | PFADD/PFCOUNT | Approximate unique count (uses < 12KB regardless of set size) |
| **Stream** | XADD/XREAD | Persistent event log, consumer groups |

### Redis Persistence

| Option | Description | Data Loss Risk | Use Case |
|--------|-------------|----------------|---------|
| **No persistence** | Pure cache | All data on restart | Ephemeral cache |
| **RDB** | Point-in-time snapshots every N seconds | Last N seconds | Fast restart, periodic backups |
| **AOF** | Append-Only File (log every write) | 0-1s (fsync policy) | Low data loss tolerance |
| **RDB + AOF** | Both together | Best protection | Primary data store |

### Redis Cluster Architecture
- Slots: 16,384 hash slots distributed across nodes
- Each key maps to slot: `slot = CRC16(key) % 16384`
- Each primary node handles N slots + has replica nodes
- Cluster handles resharding as nodes join/leave

### Cache Invalidation Deep Dive

**Problem:** Cache and DB are now two sources of truth. Keeping them in sync is hard.

**Strategy 1: TTL (Time-To-Live)**
```
SET user:123 {data} EX 300  # expires in 5 minutes
```
Simple. Always some staleness. Good for: public data, feeds, non-critical reads.

**Strategy 2: Cache-aside + Explicit Invalidation**
```
Write path: UPDATE users SET ... WHERE id=123; DEL cache:user:123
Read path: GET cache:user:123 → miss → SELECT * FROM users WHERE id=123 → SET cache:user:123
```
Strong consistency. Miss on first read after invalidation. Good for: user profiles.

**Strategy 3: Write-Through**
```
Write path: SET cache:user:123 {new_data}; UPDATE users SET ...
Read path: GET cache:user:123 (always hit after first write)
```
Strong consistency, no misses after write. Problem: cache fills with cold data.

**Strategy 4: Event-Driven Invalidation (Change Data Capture)**
```
DB write → Debezium CDC → Kafka → Cache invalidation consumer → DEL cache:key
```
Decoupled, eventually consistent. Delay ~100ms. Good for: complex invalidation rules.

## Trade-offs

| Choice | Pros | Cons |
|--------|------|------|
| Redis vs Memcached | Rich features | Slightly more memory |
| RDB persistence | Fast restart | May lose last N seconds |
| AOF persistence | Low data loss | Slower, larger files |
| TTL invalidation | Simple | Stale for TTL duration |
| Explicit invalidation | Fresh | Race conditions possible |
| CDC invalidation | Decoupled | Complexity, latency |

## FAANG Interview Tips

- Sorted sets are the secret weapon: rate limiting sliding window, leaderboards, delayed job queues
- HyperLogLog for unique user count with < 1% error using only 12KB — use it when exact count not required
- Redis Cluster vs Sentinel: Cluster for horizontal scale, Sentinel for HA on a single shard
- Mention that Redis is single-threaded for commands (avoids race conditions) but uses I/O threads for network

## Practice Questions

1. Implement a rate limiter using Redis sorted sets.
2. How would you use Redis to build a real-time leaderboard for 1M users?
3. Design a cache invalidation strategy for a product catalog that updates every few minutes.
4. What happens when Redis runs out of memory? What eviction policies are available?
5. Compare RDB and AOF persistence. When would you use each?
