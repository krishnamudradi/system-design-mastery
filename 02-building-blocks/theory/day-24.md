# Day 24 — Vector Clocks, Gossip Protocol & CRDTs

## Key Concepts

### Vector Clocks
Track causal relationships between events in distributed systems.

```
Each node maintains a vector: [nodeA_counter, nodeB_counter, nodeC_counter]

Node A sends message: A=[2,0,0] → B increments: B=[2,1,0]
Node B sends message: B=[2,1,0] → C increments: C=[2,1,1]

Comparing clocks:
  A=[3,0,0] vs B=[2,1,0]: CONCURRENT (neither dominates)
  A=[2,1,0] vs A=[2,0,0]: A happened AFTER (A dominates)
```

**Used by:** DynamoDB (to detect conflicts), Riak

### Gossip Protocol
Epidemic protocol for cluster membership and state propagation.

```
Convergence: O(log N) rounds
Each round: node picks random peer, exchanges state

Round 1: A tells B  → B knows A's state
Round 2: B tells D, A tells C  → 4 nodes know
Round 3: All nodes tell random others → exponential spread
```

**Properties:**
- No central coordinator
- Fault-tolerant (any node can fail)
- Eventually consistent
- O(log N) convergence

**Used by:** Cassandra (ring membership), Redis Cluster, Serf, Consul

### CRDTs (Conflict-free Replicated Data Types)
Data structures that can be merged without conflicts.

**G-Counter (Grow-only counter):**
```
Each node has its own counter: {A: 3, B: 5, C: 2}
Value = sum of all: 10
Merge: take max per node: merge({A:3,B:5}, {A:2,B:6}) = {A:3,B:6}
```

**OR-Set (Observed-Remove Set):**
```
Add element: tag with unique ID
Remove element: record which tagged versions are removed
Merge: union of adds, apply removes
Result: concurrent add and remove resolved correctly
```

**2P-Set, LWW-Register, PN-Counter, RGA (sequence)** are other CRDT types.

**Used by:** Redis (some modules), Riak, Figma (collaborative editing)

## Trade-offs

| Mechanism | Pros | Cons |
|-----------|------|------|
| Vector clocks | Accurate causality | O(N) size per node |
| Gossip | Scalable, fault-tolerant | Eventual convergence, high bandwidth |
| CRDTs | Conflict-free merge | Limited data types, complex semantics |

## FAANG Interview Tips

- CRDTs are the answer to "how does Google Docs resolve concurrent edits without a server?"
- Gossip is the answer to "how does Cassandra know which nodes are alive?"
- Vector clocks: mention you don't need to implement them — "DynamoDB uses vector clocks internally"
- These are Staff-level topics — knowing them differentiates you from Senior candidates

## Practice Questions

1. Two nodes concurrently update a record. How do vector clocks detect this conflict?
2. Explain how gossip protocol achieves cluster membership without a central coordinator.
3. What is a CRDT? Give an example of a G-Counter.
4. How does Cassandra use gossip for ring membership?
5. Design a collaborative document editor that works offline and syncs on reconnect. What data structures do you use?
