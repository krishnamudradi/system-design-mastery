# Day 7 — Vertical vs Horizontal Scaling

## Key Concepts

### Vertical Scaling (Scale Up)
Add more resources to a single machine: CPU, RAM, faster SSD.

**Pros:** Simple (no code change), no distributed systems complexity, strong consistency preserved
**Cons:** Physical limits, single point of failure, expensive at top end, downtime for upgrade

**Practical limits:**
- AWS: up to 192 vCPUs, 24 TB RAM (u-24tb1 instance)
- Cost grows non-linearly at top end (doubling specs = 4x cost)

### Horizontal Scaling (Scale Out)
Add more machines. Distribute load across them.

**Requirements for horizontal scaling:**
1. **Stateless services**: No session state stored in-process
2. **Load balancer**: Distributes traffic
3. **Shared state**: Cache (Redis) or DB handles shared data
4. **Data partitioning**: DB sharding or replication

### Stateless vs Stateful Services

```
STATEFUL (hard to scale):
  Request 1 → Server A (stores session) → success
  Request 2 → Server B (no session) → ERROR

STATELESS (easy to scale):
  Request 1 → Server A (reads session from Redis) → success
  Request 2 → Server B (reads session from Redis) → success
```

**Making services stateless:**
- Move session to Redis/DynamoDB
- JWT tokens (state in client-held token)
- Idempotent operations

### Auto-Scaling
Cloud platforms auto-scale based on metrics:
- **CPU-based**: Scale out when CPU > 70%
- **Request-based**: Scale out when QPS > threshold
- **Queue-depth**: Scale out when SQS queue depth rises
- **Custom metric**: Scale out on business metric

**Scale-out lag**: Instances take 1-5 minutes to start. For bursty traffic, keep min instances warm.

### Database Scaling Patterns

| Pattern | Description | Use When |
|---------|-------------|----------|
| **Read replicas** | Route reads to replicas | Read-heavy (>80% reads) |
| **Connection pooling** | PgBouncer, HikariCP | Too many connections |
| **Sharding** | Split data across DBs | Write bottleneck, data size |
| **CQRS** | Separate read/write models | Divergent read/write patterns |
| **Caching** | Redis in front of DB | Hot read data |

## Trade-offs

| Approach | Pros | Cons |
|----------|------|------|
| Vertical | Simple, no distributed issues | SPOF, cost ceiling, downtime |
| Horizontal | Unlimited scale, fault-tolerant | Distributed system complexity |
| Stateless | Easy horizontal scale | Must externalize state (Redis) |
| Read replicas | Scale reads cheaply | Replication lag, consistency |
| Sharding | Scale writes and data | Resharding complex, no cross-shard joins |

## Real-World Examples

- **Stack Overflow**: Runs on 9 servers (heavily optimized vertical) — challenges assumption that you always need horizontal
- **Netflix**: 700+ microservices, all stateless, auto-scaled on AWS
- **Twitter**: Famously moved from monolith to microservices due to scaling needs (the "fail whale" era)
- **Shopify**: Uses read replicas extensively; primary only for writes

## FAANG Interview Tips

- Start with vertical, move to horizontal when you hit limits — don't over-engineer day 1
- Stateless is the prerequisite for horizontal scaling — always ask "where is state stored?"
- Auto-scaling has warm-up time — mention pre-warming or minimum instances for spiky load
- Mention connection pooling (PgBouncer) — at 10K concurrent users, DB connections become the bottleneck before CPU

## Practice Questions

1. Your service handles 1,000 QPS and you need to scale to 100,000 QPS. Walk through the scaling strategy.
2. A session-based web app needs to scale horizontally. What changes are needed?
3. When would you choose vertical scaling over horizontal? Give a real-world scenario.
4. Your PostgreSQL primary is at 80% CPU. What are your options in order of preference?
5. Explain connection pooling and why it's necessary at scale.
