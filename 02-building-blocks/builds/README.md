# Phase 2 — Building Block Builds

Five .NET 8 projects implementing advanced distributed system building blocks.

| Build | Project | Concepts | Source |
|-------|---------|----------|--------|
| 6 | PubSubBroker | Event-driven architecture, pub/sub, fan-out | `src/PubSubBroker/` |
| 7 | RateLimiter | Token bucket + sliding window, distributed limiting | `src/RateLimiter/` |
| 8 | CircuitBreaker | Fault tolerance, state machines, half-open recovery | `src/CircuitBreaker/` |
| 9 | RedisLockManager | Distributed locks, fencing tokens, TTL | `src/RedisLockManager/` |
| 10 | MiniApiGateway | Middleware pipeline, routing, cross-cutting concerns | `src/MiniApiGateway/` |

## How to Run

```bash
cd src/
dotnet run --project PubSubBroker/
dotnet run --project RateLimiter/
dotnet run --project CircuitBreaker/
dotnet run --project RedisLockManager/
dotnet run --project MiniApiGateway/
```

## Learning Objectives

After Phase 2 builds, you should be able to:
- [ ] Explain pub/sub fan-out and how it scales vs point-to-point queues
- [ ] Implement token bucket and sliding window rate limiters from scratch
- [ ] Draw the circuit breaker state machine (Closed → Open → Half-Open)
- [ ] Explain fencing tokens and why they're needed even with Redis locks
- [ ] Describe the API gateway middleware pipeline and why it centralizes cross-cutting concerns
