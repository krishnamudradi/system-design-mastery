# Day 23 — Leader Election & Distributed Locks

## Key Concepts

### Why Leader Election?
- Only one node should perform a task (avoid duplicate processing)
- Coordinate shared resources
- Single writer in active-passive HA

### Leader Election with Zookeeper
```
All nodes try to create ephemeral node: /election/leader
First node → succeeds → becomes leader
Others → watch the node
Leader crashes → ephemeral node deleted → watchers notified → new election
```

**Ephemeral node:** Deleted when creator's session ends (connection drops).

### Leader Election with etcd (Raft-based)
```
node.TryAcquireLease(key="leader", ttl=30s)
  → If acquired: become leader, keep alive every 10s
  → If not: watch key for expiry, retry on expiry
Lease expiry without renewal → leader lost → new election
```

### Distributed Locks

**Naive Redis lock:**
```
SET lock:resource ownerToken NX EX 30
  → NX: only if not exists
  → EX 30: auto-expire in 30s (prevents deadlock if owner crashes)
Release: DEL lock:resource (only if value == ownerToken!)
```

**Problem with naive approach:** Clock skew or pause between NX and EX (old SETNX separate from EXPIRE).

**Correct approach (atomic):**
```redis
SET lock:resource ownerToken NX EX 30
// Single atomic command in modern Redis
```

**Redlock Algorithm (Multi-node):**
```
Lock in majority of N independent Redis nodes (e.g., 3 of 5)
Use quorum to prevent single-node failure affecting locks
Validity time = min_lock_time - elapsed - clock_drift
```

**Critique (Martin Kleppmann):** Redlock not safe with GC pauses — use fencing tokens.

### Fencing Tokens
Every lock acquisition returns a monotonically increasing token.

```
Client A acquires lock → token=5
Client A pauses (GC) → lock expires
Client B acquires lock → token=6
Client A resumes → sends write with token=5
Storage: rejects token=5 (seen token=6 already)
```

## Trade-offs

| Mechanism | Pros | Cons |
|-----------|------|------|
| Zookeeper | Battle-tested, watch events | Heavy dependency, Java |
| etcd | Lighter, Raft-based, K8s native | Less mature than ZK |
| Redis single-node lock | Simple, fast | Single node SPOF |
| Redlock | Multi-node HA | Complex, fencing still needed |
| Fencing tokens | Correct under failures | Storage must validate tokens |

## Real-World Examples

- **Kafka**: Uses Zookeeper (moving to KRaft) for broker leader election
- **Kubernetes**: Uses etcd for leader election of controller manager
- **HBase**: Zookeeper for region server master election
- **Microservices**: Redis lock for distributed job scheduling (one worker runs cron)

## FAANG Interview Tips

- Always mention TTL on locks to prevent deadlock on crash
- Fencing tokens are the correct answer to "what if the lock holder pauses for 60 seconds?"
- etcd is the modern answer (K8s native), Zookeeper is the classic
- Mention that locks have overhead — design to minimize lock hold time

## Practice Questions

1. Implement a distributed lock using Redis. What can go wrong?
2. What is a fencing token and why is it needed?
3. How does Zookeeper implement leader election using ephemeral nodes?
4. A cron job runs on 3 nodes. Only one should execute. How do you implement this?
5. Explain the Redlock algorithm. Is it safe? What are its limitations?
