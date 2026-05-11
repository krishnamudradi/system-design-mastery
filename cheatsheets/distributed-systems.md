# Distributed Systems Cheatsheet

## CAP Theorem

**Statement:** A distributed system can guarantee at most 2 of 3 properties:
- **C**onsistency — Every read gets the most recent write
- **A**vailability — Every request gets a response (no timeout)
- **P**artition tolerance — System works despite network partition

**Reality:** Partition tolerance is not optional — networks do partition. So the real choice is **CP vs AP**.

| Choice | Behavior during partition | Examples |
|--------|--------------------------|---------|
| **CP** | Returns error rather than stale data | HBase, etcd, Zookeeper |
| **AP** | Returns stale data rather than error | Cassandra, DynamoDB, CouchDB |

**Interview tip:** "I'll design this as an AP system — availability is critical for our users, and we can tolerate eventual consistency for the feed. We'll use techniques like read-your-writes to reduce user-visible staleness."

---

## Consistency Models (Weakest to Strongest)

| Model | Description | Example |
|-------|-------------|---------|
| **Eventual** | Eventually all nodes converge | DNS, shopping cart, social likes |
| **Monotonic Read** | Never see older data on second read | Session-pinned reads |
| **Read-Your-Writes** | You always see your own writes | Profile updates |
| **Monotonic Write** | Your writes applied in order | Collaborative doc edits |
| **Causal** | Causally related writes seen in order | Messaging apps |
| **Sequential** | All nodes see same operation order | Collaborative editing |
| **Linearizability** | Appears as single machine | Financial transactions, locks |

---

## Consensus: Raft vs Paxos

| Aspect | Raft | Paxos |
|--------|------|-------|
| **Designed for** | Understandability | Generality |
| **Leader** | Single leader per term | May have multiple proposers |
| **Log replication** | Explicit, sequential | More complex |
| **Implementation** | etcd, CockroachDB | ZooKeeper (Multi-Paxos) |
| **When to mention** | Almost always — "I'd use etcd/Raft for leader election" | Only if asked about distributed consensus theory |

---

## Distributed Clocks

| Mechanism | Description | Use When |
|-----------|-------------|----------|
| **Wall clock (NTP)** | Real time, can drift | Approximate timestamps |
| **Logical clock (Lamport)** | Monotonic counter, captures happens-before | Event ordering |
| **Vector clock** | Per-node counter, detects conflicts | Conflict detection (DynamoDB) |
| **Hybrid Logical Clock (HLC)** | Combines wall + logical | CockroachDB, distributed SQL |

---

## Vector Clocks

```
Process A: [A:1, B:0, C:0] → sends to B
Process B: [A:1, B:1, C:0] → sends to C
Process C: [A:1, B:1, C:1]

If A sends [A:2, B:0, C:0] and C has [A:1, B:1, C:1]:
  [A:2, B:0, C:0] vs [A:1, B:1, C:1] → CONCURRENT (conflict!)
```

---

## Gossip Protocol

**How:** Each node periodically picks a random peer and exchanges state.

**Properties:**
- Eventual convergence (in O(log N) rounds)
- Fault tolerant (no single coordinator)
- Scalable (O(log N) messages per node)

**Uses:** Cassandra (ring membership), Redis Cluster, Serf

---

## Leader Election

**Algorithm choices:**
1. **Bully algorithm** — highest ID wins (simple, but chatty)
2. **Raft** — log-based, term-based elections (production standard)
3. **Zookeeper / etcd** — use ephemeral nodes or leases

**Fencing tokens:** After election, winner gets a monotonically increasing token. All writes to shared resource must include token; reject stale tokens.

---

## Two-Phase Commit (2PC)

```
Coordinator → Prepare → All participants
All participants → Vote (Yes/No) → Coordinator
If all Yes: Coordinator → Commit → All participants
If any No:  Coordinator → Abort → All participants
```

**Problem:** Coordinator failure after Prepare = participants blocked forever.

**Fix:** Use **Saga pattern** (distributed transactions via compensating transactions) or **3PC** (adds pre-commit phase).

---

## Saga Pattern

**Choreography:** Services react to events (no central coordinator)  
**Orchestration:** Central saga orchestrator coordinates compensating transactions

```
Order Saga:
  1. Reserve Inventory → success
  2. Charge Payment → fail
  3. Release Inventory (compensating transaction)
```

---

## Consistent Hashing

```
Virtual ring: 0 → 360 degrees
Node positions: hash(node_id) mod 360
Key placement: hash(key) mod 360 → first node clockwise

Adding node: only keys between new node and predecessor move
Virtual nodes: 150 vnodes per physical node for even distribution
```

**Interview tip:** "I'll use consistent hashing to minimize key redistribution when nodes join or leave. Each physical node has 150 virtual nodes to ensure even load distribution."
