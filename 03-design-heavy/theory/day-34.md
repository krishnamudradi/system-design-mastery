# Day 34 — Top 20 System Design Patterns

## Patterns Reference

### 1. CQRS (Command Query Responsibility Segregation)
Separate read and write models. Write to normalized DB; read from denormalized projections.

### 2. Event Sourcing
Store events as source of truth. Rebuild state by replaying events. Provides audit log and time-travel.

### 3. Saga Pattern
Distributed transactions via sequence of local transactions with compensating rollbacks.

### 4. Outbox Pattern
Write event to DB table in same transaction as state change. Separate process publishes to broker. Ensures at-least-once delivery without dual-write race conditions.

```
Transaction:
  UPDATE orders SET status = 'paid'
  INSERT INTO outbox (event_type, payload) VALUES ('PaymentProcessed', {...})
  COMMIT

Outbox publisher (polls outbox table):
  SELECT unpublished → Publish to Kafka → Mark as published
```

### 5. Strangler Fig
Gradually replace monolith by routing new features to new services. Monolith handles rest. Eventually monolith is "strangled."

### 6. Sidecar
Deploy helper container alongside main container. Handles cross-cutting concerns (logging, auth, TLS). Service mesh uses sidecar (Envoy proxy).

### 7. Ambassador
Proxy that handles remote service communication (retries, circuit breaking, auth). Client talks to Ambassador; Ambassador talks to backend.

### 8. Anti-Corruption Layer
Translate between two different domain models. Prevents legacy domain concepts from polluting new domain.

### 9. Bulkhead
Isolate resources per dependency. Thread pool per downstream service. Failure in one pool doesn't affect others.

### 10. Circuit Breaker
Closed → Open → Half-Open state machine. Prevents cascading failures by failing fast when downstream is unhealthy.

### 11. Retry with Exponential Backoff + Jitter
```
Retry attempt N: wait = min(base × 2^N, max) + random(0, jitter)
```
Jitter prevents thundering herd on simultaneous retries.

### 12. Cache-Aside (Lazy Loading)
Application checks cache on read; on miss, reads DB and populates cache. Cache only holds what's been accessed.

### 13. Write-Through Cache
Write goes to cache AND DB simultaneously. Cache always has fresh data. Higher write latency.

### 14. Read Replicas
Scale reads by routing to replica DBs. Write goes to primary. Replication lag is the trade-off.

### 15. Sharding (Horizontal Partitioning)
Split data across multiple DB nodes by shard key. Scale writes and storage. Consistent hashing minimizes redistribution.

### 16. Two-Phase Commit (2PC)
Coordinator sends Prepare; all vote; Coordinator commits or aborts. Blocking on coordinator failure — prefer Saga in microservices.

### 17. Backpressure
Consumer signals producer to slow down when overwhelmed. Prevents buffer overflow and cascading failures.

```
Producer → Queue → Consumer
Consumer full → Signal backpressure → Producer slows down
```

### 18. Rate Limiting (Token Bucket)
Refill bucket at rate R; consume on request; reject when empty. Allows burst up to bucket capacity.

### 19. Blue-Green Deployment
Two identical environments. Switch traffic from Blue (old) to Green (new) atomically. Instant rollback by switching back.

### 20. Canary Deployment
Gradually route percentage of traffic to new version. Monitor metrics. Expand if healthy, rollback if not.

```
Week 1: 1% → v2
Week 2: 10% → v2
Week 3: 50% → v2
Week 4: 100% → v2
```

## Quick Reference Table

| Pattern | Problem Solved |
|---------|---------------|
| CQRS | Read/write performance mismatch |
| Event Sourcing | Audit trail, time-travel |
| Saga | Distributed transactions |
| Outbox | Reliable event publishing |
| Strangler Fig | Monolith migration |
| Sidecar | Cross-cutting concerns |
| Bulkhead | Failure isolation |
| Circuit Breaker | Cascade failure prevention |
| Cache-Aside | Read performance |
| Read Replicas | Read scaling |
| Sharding | Write scaling, data scale |
| Backpressure | Consumer protection |
| Canary | Risk-reduced deployments |

## FAANG Interview Tips

- Pattern recognition is Staff-level: "This is the Outbox pattern — we write the event in the same transaction as the state change"
- Canary + feature flags + automated rollback = the gold standard deployment strategy
- Backpressure is often overlooked — mention it when designing any producer-consumer system
- Know which patterns compose: Circuit Breaker + Retry + Bulkhead = resilient service client

## Practice Questions

1. How does the Outbox pattern guarantee reliable event publishing?
2. When would you use Blue-Green vs Canary deployment?
3. Explain backpressure. Give a concrete system design example.
4. Which pattern would you use for a gradual monolith-to-microservices migration?
5. Compose a resilient microservice using 3 patterns from this list.
