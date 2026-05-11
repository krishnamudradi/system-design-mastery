# Day 13 — Database Replication: Sync vs Async

## Key Concepts

### Why Replication?
1. **High availability**: If primary fails, replica takes over
2. **Read scalability**: Route reads to replicas
3. **Geographic distribution**: Replica in each region
4. **Backup**: Replica for backups without impacting primary

### Single-Leader Replication
One primary accepts writes; replicas receive changes.

```
[Clients] → Writes → [Primary DB]
                         ↓ Replication log
              [Replica 1]  [Replica 2]  [Replica 3]
[Clients] → Reads ────────────────────────────────
```

**Replication log types:**

| Type | How | Pros | Cons |
|------|-----|------|------|
| **Statement-based** | Replicate SQL statements | Small log | Non-deterministic (NOW(), RAND()) |
| **WAL shipping** | Replicate WAL bytes | Exact copy | Tied to DB version |
| **Row-based** | Log before/after of each row | Deterministic | Larger log |
| **Logical replication** | Logical row changes | Version-agnostic | More complex |

### Synchronous vs Asynchronous Replication

| Aspect | Synchronous | Asynchronous |
|--------|-------------|--------------|
| **Durability** | Write confirmed when replica ACKs | Primary confirms without waiting |
| **Data loss** | Zero (if primary + replica fail together, still safe) | Possible (primary confirms, then fails before replica catches up) |
| **Latency** | Higher (waits for replica ACK) | Lower (immediate ACK) |
| **Availability** | Lower (primary must wait for replica) | Higher |
| **Use case** | Financial transactions | Social feeds, analytics |

**Semi-synchronous**: At least 1 replica ACKs before commit (MySQL default-ish). Balance of durability and performance.

### Replication Lag
Asynchronous replicas trail the primary by some amount (ms to seconds).

**Problems from replication lag:**
1. **Read-your-writes**: User posts comment, reads from replica (doesn't see own comment)
   - Fix: Read own writes from primary; use session-pinned reads
2. **Monotonic reads**: User sees old state after seeing new state (different replica)
   - Fix: Sticky session to same replica, or use primary
3. **Consistent prefix reads**: User sees effects before causes
   - Fix: Cassandra's `LOCAL_QUORUM`, or serialize writes per-shard

### Multi-Leader Replication
Multiple primaries accept writes. Each primary replicates to others.

**Use case:** Multi-datacenter deployments (each DC has a primary)

**Problem:** Write conflicts — same row updated in two DCs simultaneously.

**Conflict resolution:**
- **Last-write-wins (LWW)**: Timestamp decides — data loss possible
- **CRDT**: Data structures that merge automatically (counters, sets)
- **Custom logic**: Application resolves conflicts (like Git merge)

### Leaderless Replication (Dynamo-style)
No primary. Writes go to N nodes, reads from R nodes.

```
Write: send to all replicas, W must acknowledge
Read:  send to all replicas, R must respond, pick latest version
Quorum: W + R > N → strong consistency
```

Common: N=3, W=2, R=2 → quorum = 4 > 3 → consistent

**Used by:** Cassandra, DynamoDB, Riak

## Trade-offs

| Decision | Pros | Cons |
|----------|------|------|
| Sync replication | Zero data loss | Higher write latency |
| Async replication | Low write latency | Possible data loss, stale reads |
| Multi-leader | DC-local writes, HA | Conflict resolution complexity |
| Leaderless | No leader SPOF | Quorum complexity, anti-entropy repair |

## Real-World Examples

- **PostgreSQL**: Streaming replication (async by default), synchronous_commit setting for sync
- **MySQL**: Semi-synchronous replication with at least 1 replica ACK
- **Cassandra**: Leaderless, tunable consistency (ONE, QUORUM, ALL)
- **CockroachDB**: Synchronous Raft-based replication across nodes

## FAANG Interview Tips

- Read-your-writes is the most common replication lag trap — know the solution (session affinity or primary reads)
- Mention that synchronous replication = write latency at least = replication network RTT
- For geographic replication: async between regions (150ms RTT makes sync infeasible)
- Cassandra's `LOCAL_QUORUM` = quorum within the local DC — avoids cross-DC latency

## Practice Questions

1. Explain the difference between synchronous and asynchronous replication. What are the durability implications?
2. A user posts a photo and immediately doesn't see it. What's the likely cause and fix?
3. You're designing a multi-region database. Should you use synchronous or asynchronous cross-region replication?
4. What is replication lag and how do you measure and mitigate it?
5. Cassandra uses leaderless replication with quorums. Explain how W=2, R=2, N=3 provides consistency.
