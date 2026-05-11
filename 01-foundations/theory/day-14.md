# Day 14 — Partitioning, Sharding & Consistent Hashing

## Key Concepts

### Why Shard?
Single DB node limits:
- Storage: Max ~50 TB on one machine economically
- Write throughput: ~10K QPS max (PostgreSQL with indexes)
- Memory: Query cache limited by RAM

Sharding splits data across multiple DB nodes.

### Partitioning Strategies

| Strategy | How | Pros | Cons |
|----------|-----|------|------|
| **Range** | Shard by key range (A-M, N-Z) | Simple, range queries easy | Hot spots if data skewed |
| **Hash** | Shard by hash(key) % N | Even distribution | Range queries go to all shards |
| **Directory** | Lookup table: key → shard | Flexible, move data easily | Lookup table is SPOF |
| **Consistent Hashing** | Virtual ring, hash-based | Minimal redistribution on add/remove | More complex |
| **Geographic** | Shard by region/country | Data locality, compliance | Cross-region queries |

### Hash Sharding Problem
```
key → shard = hash(key) % N

Add 1 shard (N=4 → N=5):
  hash("user123") % 4 = 2  (old shard)
  hash("user123") % 5 = 3  (new shard — DATA MOVED!)
Result: 80% of data moves! Massive disruption
```

### Consistent Hashing (Solution)
Map servers and keys to positions on a virtual ring (0 to 2^32).

```
          0
    ┌─────┴─────┐
    │           │
  node-C     node-A
    │           │
  node-B─────key123
         (goes to nearest node clockwise)
```

**Adding a node:** Only keys between new node and its predecessor move → ~1/N of keys move.

**Virtual nodes:** Each physical node gets K virtual positions on the ring (e.g., 150 vnodes). Ensures even distribution.

```csharp
// Consistent hashing ring concept
var ring = new SortedDictionary<uint, string>();

void AddNode(string node, int vnodes = 150)
{
    for (int i = 0; i < vnodes; i++)
    {
        uint hash = MD5Hash($"{node}-{i}");
        ring[hash] = node;
    }
}

string GetNode(string key)
{
    uint hash = MD5Hash(key);
    // Find first node >= hash (wrap around if needed)
    return ring.First(kvp => kvp.Key >= hash).Value;
}
```

### Hot Spots and Mitigation

**Hot partition problem:** `hash("celebrity_123") % 100 = 45` — shard 45 gets all celebrity traffic.

**Solutions:**
1. Add random prefix: `hash(key + random(1..100))` — 100x spread, reads must query all
2. Rate limit hot keys at application level
3. In-memory caching for hot keys
4. Redis for extremely hot data (bypass DB entirely)

### Cross-Shard Operations

| Operation | Challenge | Solution |
|-----------|-----------|----------|
| JOIN across shards | Expensive, requires scatter-gather | Denormalize, or enforce foreign keys stay in same shard |
| Global ORDER BY | Must sort all results | Limit use, use approximate sorts |
| Distributed transactions | 2PC, saga | Avoid by designing for single-shard writes |
| Count(*) | Must aggregate all shards | Use approximate counting (HLL) |

## Trade-offs

| Decision | Pros | Cons |
|----------|------|------|
| Hash sharding | Even distribution | Range queries fan out |
| Range sharding | Range queries efficient | Hot spots on skewed data |
| More shards | More parallelism | More cross-shard ops |
| Fewer shards | Simpler | Each shard gets more traffic |
| Consistent hashing | Minimal redistribution | More complex to implement |

## Real-World Examples

- **Cassandra**: Uses consistent hashing + virtual nodes for data distribution
- **DynamoDB**: Consistent hashing on partition key for item distribution
- **MongoDB Atlas**: Range-based sharding with `mongos` query router
- **Redis Cluster**: 16,384 hash slots via CRC16 (form of consistent hashing)
- **Vitess** (YouTube/Slack): MySQL sharding middleware with consistent hashing

## FAANG Interview Tips

- Consistent hashing is the correct answer for "how do you add/remove nodes without massive data movement"
- Virtual nodes (vnodes) = each physical node gets many ring positions = better balance
- When designing shard key: avoid user_id if you have hot users; prefer `tenant_id` or composite keys
- Resharding (repartitioning) is painful — design shard count with growth in mind (start with 2x future estimate)

## Practice Questions

1. Explain consistent hashing. What problem does it solve over simple hash modulo?
2. How do virtual nodes improve consistent hashing?
3. Design the sharding strategy for a social network's user posts. What's your shard key?
4. A shard receives 10x the traffic of others. How do you detect and fix this?
5. Your team wants to reshard from 8 shards to 16. Walk through the migration strategy.
