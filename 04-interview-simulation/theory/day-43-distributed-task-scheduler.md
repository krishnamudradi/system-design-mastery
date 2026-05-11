# Day 43 — Distributed Task Scheduler

## Key Concepts
- Cron-style triggers vs event-driven triggers
- Exactly-once execution using idempotency keys + DB row locks
- Worker heartbeat & dead worker detection
- Task DAG dependencies (fan-in/fan-out)
- Priority queues & dead-letter queues (DLQ)

## Architecture Notes
```
Client → Scheduler API → Task DB (PostgreSQL)
                              ↓
                        Dispatcher (polls ready tasks)
                              ↓
                    Worker Pool (pull-based via queue)
                              ↓
                    Result Store + Status DB
```
- Dispatcher runs on a single leader (use leader election via Redis SETNX or etcd)
- Workers poll queue (SQS/Kafka), execute, update status, release lock
- Use `scheduled_at` + `locked_until` columns for safe dispatch

## Trade-offs

| Approach A — Push (Dispatcher pushes to workers) | Approach B — Pull (Workers poll queue) |
|---|---|
| Low latency dispatch | Workers control their own load |
| Dispatcher becomes bottleneck | Easier horizontal scaling |
| Hard to back-pressure | Natural back-pressure |
| Prefer for small fleets | Prefer for large, bursty workloads |

## RANCS Walkthrough
- **R** — Schedule jobs at intervals; support one-time and recurring; at-least-once with dedup
- **A** — Scheduler API → Task DB → Dispatcher → Message Queue → Workers
- **N** — 1M tasks/day = ~12 tasks/sec; 10KB avg payload → 120KB/s throughput
- **C** — TaskDB, Dispatcher (leader-elected), Worker Pool, DLQ, Status Store
- **S** — Partition task queue by tenant; shard task DB by task_id hash

## Mistakes to Avoid
- Not handling worker crashes (use heartbeat + task timeout + re-enqueue)
- Missing idempotency → double execution
- Polling too frequently → thundering herd (use exponential backoff)
- No DLQ → failed tasks lost silently
- Single dispatcher with no failover

## Reflection
> What's the trickiest part? Exactly-once semantics. You can't guarantee it end-to-end, so design for idempotent tasks and detect duplicates at the application layer.
