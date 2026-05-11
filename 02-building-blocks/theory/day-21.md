# Day 21 — Advanced Sharding & Distributed Consensus

## Key Concepts

### Sharding Deep Dive

**Shard key selection criteria:**
1. **Cardinality**: Enough distinct values to spread across shards
2. **Frequency**: Avoid shard keys with highly skewed access (celebrity problem)
3. **Monotonicity**: Avoid ever-increasing keys (Cassandra anti-pattern — hotspot on last shard)
4. **Query alignment**: Queries should target single shards when possible

**Anti-patterns:**
```
BAD: Shard key = timestamp (all writes go to latest shard)
BAD: Shard key = user_status (low cardinality — only 3 values)
GOOD: Shard key = user_id % N (if users aren't celebrities)
GOOD: Shard key = tenant_id (SaaS, each tenant isolated)
GOOD: Shard key = hash(user_id) (distributes celebrities)
```

### Raft Consensus Algorithm

**Purpose:** Get a distributed cluster to agree on a sequence of values (leader election + log replication).

**Three roles:** Leader, Follower, Candidate

**Leader election:**
```
All start as Followers
Follower times out (no heartbeat) → becomes Candidate
Candidate: increments term, votes for self, requests votes from peers
If majority votes → becomes Leader
Leader sends heartbeats (empty AppendEntries) to prevent new elections
```

**Log replication:**
```
Client → Leader (write request)
Leader → AppendEntries to all Followers
Majority ACK → Leader commits → responds to client
Leader → sends committed index to followers (they apply to state machine)
```

**Safety guarantees:**
- At most one leader per term
- Leader has all committed entries (Election Restriction)
- Committed entries never lost

**Used by:** etcd, CockroachDB, TiKV, Consul

### Paxos vs Raft

| Aspect | Paxos | Raft |
|--------|-------|------|
| **Designed for** | Generality | Understandability |
| **Leader** | Can have concurrent proposers | Single leader |
| **Implementation** | Hard (multi-Paxos not specified) | Clear spec |
| **Used by** | Chubby (Google), Zookeeper (Multi-Paxos) | etcd, CockroachDB |

**Mention in interviews:** *"I'd use etcd for distributed coordination — it implements Raft, which is the most widely understood and implemented consensus algorithm."*

## Trade-offs

| Decision | Pros | Cons |
|----------|------|------|
| Hash shard key | Even distribution | Range queries expensive |
| Composite shard key | Multi-dim queries | Complex routing |
| Raft consensus | Understandable, correct | Leader bottleneck |
| Paxos | More general | Hard to implement correctly |

## FAANG Interview Tips

- Never pick a monotonically increasing shard key (timestamps, auto-increment IDs)
- Raft is the right answer for "how does a distributed KV store achieve consensus"
- Quorum = majority = N/2 + 1 nodes must agree for commit
- Split-brain prevention: only partition with quorum becomes leader

## Practice Questions

1. What makes a good shard key? What makes a bad one?
2. Explain the Raft leader election process.
3. What is split-brain in a distributed system? How does Raft prevent it?
4. You have a Cassandra cluster with a hot partition. What's the cause and how do you fix it?
5. Explain how etcd uses Raft to implement distributed locks.
