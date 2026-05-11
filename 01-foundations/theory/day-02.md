# Day 2 — CAP Theorem, ACID & Consistency Models

## Key Concepts

### CAP Theorem (Brewer's Theorem)
A distributed system can guarantee at most **2 of 3**:
- **C**onsistency: Every read returns the most recent write
- **A**vailability: Every request gets a non-error response
- **P**artition tolerance: System continues despite network partition

**Critical insight:** Network partitions WILL happen. So the real choice is **CP vs AP**.

```
CP: Return error rather than stale data (banking, inventory)
AP: Return stale data rather than error (social feeds, DNS)
```

### ACID Properties
Guarantee reliable DB transactions:

| Property | Meaning | How Achieved |
|----------|---------|--------------|
| **Atomicity** | All-or-nothing — either whole transaction commits or nothing | Undo logs, rollback |
| **Consistency** | Data always moves from valid state to valid state | Constraints, triggers |
| **Isolation** | Concurrent transactions don't see each other's partial state | MVCC, locking |
| **Durability** | Committed transactions survive crashes | WAL, fsync |

### Isolation Levels (SQL Standard)

| Level | Dirty Read | Non-Repeatable Read | Phantom Read |
|-------|------------|---------------------|--------------|
| Read Uncommitted | possible | possible | possible |
| Read Committed | prevented | possible | possible |
| Repeatable Read | prevented | prevented | possible |
| Serializable | prevented | prevented | prevented |

PostgreSQL default: **Read Committed**. MySQL InnoDB default: **Repeatable Read**.

### Consistency Models (Spectrum)

```
Strongest <-------------------------------------------------> Weakest
Linearizability -> Sequential -> Causal -> Read-your-writes -> Eventual
```

| Model | Guarantee | Use Case |
|-------|-----------|----------|
| Linearizability | Real-time total order | Distributed locks, financial |
| Sequential | All see same order | Collaborative editing |
| Causal | Related ops ordered | Messaging |
| Read-your-writes | See own writes | Profile updates |
| Eventual | Converges eventually | DNS, CDN, likes |

## Trade-offs

| Decision | Chose | Gave Up |
|----------|-------|---------|
| Strong consistency | Correctness | Availability, latency |
| Eventual consistency | Availability, throughput | Correctness (temporary) |
| Serializable isolation | Correctness | Throughput (lock contention) |
| Read Committed | Throughput | Some anomaly protection |

## Real-World Examples

- **Cassandra**: AP system. Uses tunable consistency (W+R>N for quorum reads)
- **Zookeeper**: CP system. Used for distributed locks, leader election
- **DynamoDB**: AP by default, with optional strongly consistent reads (double cost)
- **PostgreSQL**: Single-node CA; add replication = choose CP or AP

## FAANG Interview Tips

- Always say: *"I'm designing this as an AP system because availability is critical and we tolerate eventual consistency for the feed"*
- Know the difference between ACID consistency and CAP consistency — they're different concepts
- MVCC (Multi-Version Concurrency Control): PostgreSQL's way to provide isolation without excessive locking — readers don't block writers
- Mention that BASE is the NoSQL answer to ACID: Basically Available, Soft state, Eventually consistent

## Practice Questions

1. A distributed system is partitioned. Which do you sacrifice — consistency or availability? Justify.
2. Explain MVCC and how it helps with read-write concurrency.
3. What isolation level would you use for a banking transaction? Why?
4. Is Cassandra a CP or AP system? What controls this?
5. Design a system that provides eventual consistency for a social media "like" count but strong consistency for a bank balance.
