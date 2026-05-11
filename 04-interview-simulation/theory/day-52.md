# Day 52 — Mock Design: Distributed Task Scheduler (Airflow/Celery)

> **TLDR**
> A distributed task scheduler is a correctness and reliability problem: tasks must run exactly once (or at-least-once with idempotent tasks), on time, with observable status, and without a single point of failure. The interview hard parts are exactly-once execution, distributed locking for singleton tasks, and the heartbeat/failover mechanism for workers.

---

## 45-Minute Mock Walkthrough

### Phase R — Requirements (Minutes 0–7)

**Clarifying questions and answers:**

| Question | Answer |
|----------|--------|
| Trigger types? | Cron-style (periodic) + event-triggered + one-shot |
| Task dependencies? | DAG-based — Task B runs after Task A completes |
| Execution guarantee? | At-least-once with idempotent tasks; exactly-once for critical tasks |
| Scale? | 1M task definitions; 100K task executions/day; peak 10K concurrent workers |
| Observability? | Task status, duration histogram, failure rate, retry count |
| Retry policy? | Configurable per task: max retries, backoff strategy |
| Singleton tasks? | Some tasks must have at most one concurrent execution |
| SLA? | Task must start within 60s of scheduled time (trigger accuracy) |

**Requirement table:**

```
┌──────────────────────────────────────────────────────────────────────┐
│ REQUIREMENT TABLE — Distributed Task Scheduler                       │
├─────────────────────┬────────────────────────────────────────────────┤
│ Functional          │                                                │
│  Schedule task      │ Cron expression or event trigger               │
│  Define DAG         │ Directed acyclic graph of task dependencies    │
│  Execute task       │ Workers pull tasks, run, report status         │
│  Retry on failure   │ Configurable max retries + backoff             │
│  Singleton lock     │ Prevent concurrent execution of same task      │
│  Observe status     │ Per-task: pending/running/succeeded/failed     │
├─────────────────────┼────────────────────────────────────────────────┤
│ Non-Functional      │                                                │
│  Scale              │ 100K executions/day, 10K concurrent workers    │
│  Trigger accuracy   │ P99 task starts within 60s of schedule         │
│  Availability       │ 99.9% — scheduler must survive single-node loss│
│  Idempotency        │ Tasks must be idempotent (at-least-once safe)  │
├─────────────────────┼────────────────────────────────────────────────┤
│ Out of Scope        │ Visual DAG editor, streaming tasks, real-time  │
└─────────────────────┴────────────────────────────────────────────────┘
```

---

### Phase A — Architecture (Minutes 7–17)

```
User / API Client
        │ REST
        ▼
┌─────────────────┐
│  Scheduler API  │ ← CRUD for task definitions, DAGs, triggers
└────────┬────────┘
         │
    ┌────┴────────────────────────────────┐
    ▼                                     ▼
┌──────────────────┐             ┌────────────────────┐
│  Task Store      │             │  Trigger Engine    │
│  (Postgres)      │             │  (Leader-elected   │
│                  │             │   cron scanner)    │
│  task_definitions│             └────────┬───────────┘
│  task_runs       │                      │ Enqueue due tasks
│  dag_edges       │                      ▼
└──────────────────┘             ┌────────────────────┐
                                 │  Task Queue        │
                                 │  (Kafka / Redis    │
                                 │   Streams)         │
                                 └────────┬───────────┘
                                          │ Pull
                    ┌─────────────────────┴────────────────────┐
                    ▼                     ▼                     ▼
             ┌──────────┐         ┌──────────┐         ┌──────────┐
             │ Worker 1 │         │ Worker 2 │         │ Worker N │
             │ (heartbt)│         │ (heartbt)│         │ (heartbt)│
             └────┬─────┘         └──────────┘         └──────────┘
                  │ status updates
                  ▼
         ┌────────────────────┐
         │  Task Status Store │ ← Redis (hot) + Postgres (durable)
         │  + Metrics Sink    │
         └────────────────────┘
```

**Key design decision: The trigger engine is leader-elected.**
Only one instance scans for due cron tasks at a time. Leader election uses a Postgres advisory lock or Redis SETNX with TTL. This prevents double-triggering a cron task.

---

### Phase N — Capacity Estimates (Minutes 17–22)

```
Task executions:
  100K executions/day = 100K / 86,400 ≈ 1.2 executions/s (very low average)
  Bursty: morning ETL jobs → peak 500 executions/s

Task store:
  1M task definitions × 2 KB avg = 2 GB → small Postgres instance
  100K runs/day × 365 = 36.5M runs/year × 1 KB = 36.5 GB/year → fine

Status updates:
  Each run: 3–5 status transitions (pending → running → succeeded/failed)
  = 100K × 5 = 500K writes/day ≈ 6 writes/s → trivial

Worker heartbeats:
  10K workers × 1 heartbeat/30s = 333 heartbeats/s → Redis SET/GET fine

Trigger engine scan:
  Scan task_definitions WHERE next_run_at <= NOW()
  At 1M tasks with proper index on next_run_at: < 10ms per scan
  Scan frequency: every 10 seconds
```

---

### Phase C — Component Deep Dives (Minutes 22–38)

#### Deep Dive 1: Exactly-Once Execution via Idempotent Tasks + DB Lock

True exactly-once delivery is expensive (requires distributed transactions). The practical approach is **at-least-once delivery + idempotent task logic**.

**Mechanism 1 — Optimistic lock in task_runs:**

```sql
CREATE TABLE task_runs (
    run_id          UUID         PRIMARY KEY DEFAULT gen_random_uuid(),
    task_id         UUID         NOT NULL,
    scheduled_at    TIMESTAMPTZ  NOT NULL,
    status          VARCHAR(20)  NOT NULL DEFAULT 'PENDING',
    worker_id       UUID,
    started_at      TIMESTAMPTZ,
    completed_at    TIMESTAMPTZ,
    retry_count     INT          NOT NULL DEFAULT 0,
    idempotency_key VARCHAR(128) NOT NULL UNIQUE,  -- task_id + scheduled_at
    error           TEXT,
    CONSTRAINT unique_scheduled_run UNIQUE (task_id, scheduled_at)
);
```

The `UNIQUE (task_id, scheduled_at)` constraint ensures the trigger engine cannot enqueue the same cron tick twice, even if it fires the scan twice due to a race.

**Mechanism 2 — Worker claim:**

```csharp
public async Task<TaskRun?> ClaimNextTaskAsync(Guid workerId,
                                                CancellationToken ct)
{
    // Atomic claim using SELECT FOR UPDATE SKIP LOCKED
    // This is Postgres-specific and avoids pessimistic lock contention
    return await _db.QueryFirstOrDefaultAsync<TaskRun>(@"
        UPDATE task_runs
        SET    status    = 'RUNNING',
               worker_id = @workerId,
               started_at = NOW()
        WHERE  run_id = (
            SELECT run_id FROM task_runs
            WHERE  status = 'PENDING'
            ORDER BY scheduled_at ASC
            LIMIT 1
            FOR UPDATE SKIP LOCKED
        )
        RETURNING *",
        new { workerId });
}
```

`SELECT FOR UPDATE SKIP LOCKED` ensures two workers cannot claim the same task — a critical pattern for job queues.

---

#### Deep Dive 2: Worker Heartbeat and Failure Detection

Workers must signal liveness so the scheduler can re-enqueue tasks from dead workers.

```csharp
public class WorkerHeartbeatService : BackgroundService
{
    private readonly IRedisDatabase _redis;
    private readonly Guid           _workerId;

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            // Heartbeat key expires if not renewed within 60s
            await _redis.StringSetAsync(
                $"worker:heartbeat:{_workerId}",
                DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                expiry: TimeSpan.FromSeconds(60));

            await Task.Delay(TimeSpan.FromSeconds(15), ct);
        }
    }
}

// Reaper: runs every 30s, finds stale workers and re-enqueues their tasks
public class WorkerReaperService : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            var staleWorkers = await _workerRegistry.GetStaleWorkersAsync(
                staleSince: DateTimeOffset.UtcNow.AddSeconds(-90), ct);

            foreach (var worker in staleWorkers)
            {
                await _taskStore.RequeuePendingTasksForWorkerAsync(
                    worker.WorkerId, ct);
            }

            await Task.Delay(TimeSpan.FromSeconds(30), ct);
        }
    }
}
```

---

#### Deep Dive 3: DAG Task Dependencies

```sql
CREATE TABLE dag_edges (
    dag_id          UUID NOT NULL,
    upstream_task   UUID NOT NULL REFERENCES task_definitions(task_id),
    downstream_task UUID NOT NULL REFERENCES task_definitions(task_id),
    PRIMARY KEY (dag_id, upstream_task, downstream_task)
);
```

**DAG execution algorithm:**
```
1. Trigger engine starts a DAG run: insert a run row for every task in the DAG.
2. Tasks with no upstream dependencies (root tasks) are set to PENDING.
3. All other tasks are set to WAITING.
4. When a task transitions to SUCCEEDED:
     SELECT downstream_task FROM dag_edges WHERE upstream_task = {completed_id}
     For each downstream:
       Check if ALL upstream tasks are SUCCEEDED.
       If yes: set downstream status to PENDING (now eligible for workers).
5. If any task FAILS: mark downstream tasks as BLOCKED.
```

Cycle detection: run topological sort on the DAG definition at creation time and reject cycles.

---

#### Deep Dive 4: Distributed Locking for Singleton Tasks

Some tasks must run with at most one concurrent execution (e.g., a database vacuum that cannot overlap with itself).

```csharp
public async Task RunSingletonTaskAsync(Guid taskId,
                                         Func<CancellationToken, Task> work,
                                         CancellationToken ct)
{
    var lockKey     = $"singleton:{taskId}";
    var lockToken   = Guid.NewGuid().ToString();
    var lockTimeout = TimeSpan.FromMinutes(30);

    // Acquire distributed lock (Redis SET NX PX)
    bool acquired = await _redis.StringSetAsync(
        lockKey, lockToken, lockTimeout, When.NotExists);

    if (!acquired)
    {
        _logger.LogInformation(
            "Singleton task {TaskId} is already running. Skipping.", taskId);
        return;
    }

    try
    {
        await work(ct);
    }
    finally
    {
        // Release lock only if we still own it (Lua script for atomicity)
        await _redis.ScriptEvaluateAsync(@"
            if redis.call('get', KEYS[1]) == ARGV[1] then
                return redis.call('del', KEYS[1])
            else
                return 0
            end",
            new RedisKey[]  { lockKey   },
            new RedisValue[] { lockToken });
    }
}
```

---

#### Deep Dive 5: Observability — Task Duration Histogram

```
Metric: task_duration_seconds (histogram, P50/P90/P99 per task_type)
Labels: task_type, status (SUCCEEDED/FAILED), retry_count

Alert rules:
  - P99 task duration > 2× baseline (sudden slowdown)
  - DLQ depth > 100 (tasks exhausting retries)
  - Worker count < 80% of target (fleet degradation)
  - Trigger accuracy: task_start_delay_seconds P99 > 60s
```

---

### Phase S — Scaling Discussion (Minutes 38–43)

| Bottleneck | Resolution |
|-----------|-----------|
| Trigger engine: single leader | Active-passive failover via leader election; < 30s failover |
| Task queue at 10K+ tasks/s | Kafka with 50 partitions; consumer group scales horizontally |
| Task status store | Redis for hot data (last 24h); Postgres for history |
| Worker pool size | Auto-scaling group; scale by queue depth metric |
| DAG dependency check | Materialised WAITING state; only re-check on upstream completion |

---

## Debrief + Scoring Rubric

| Dimension | Strong Hire | Hire | No Hire |
|-----------|------------|------|---------|
| Exactly-once | Idempotent tasks + DB unique constraint + SELECT FOR UPDATE SKIP LOCKED | Idempotency mentioned | "Just use at-most-once" |
| Worker heartbeat | Heartbeat TTL + reaper re-enqueues stale tasks | Heartbeat mentioned | Not addressed |
| DAG execution | Topological traversal, WAITING state, cycle detection | DAG mentioned | Single task only |
| Singleton lock | Redis SET NX + compare-and-delete Lua script | Lock mentioned | Not mentioned |
| Observability | Duration histogram, DLQ depth alert, trigger accuracy | Metrics mentioned | Not mentioned |
| Dead-letter queue | After N retries → DLQ + alert | Retry logic only | No error handling |

---

## Cross-References

- Day 43: RANCS — use the full 45-min structure for this mock.
- Day 45: Estimation — low average QPS but bursty peaks require queue buffering.
- Day 47: Deep dive strategies — heartbeat/failover and singleton lock are the premium signals.
- Day 48: Trade-off articulation — at-least-once vs exactly-once is the core trade-off.

---

## Interview Checklist

- [ ] State that exactly-once requires idempotent tasks plus a UNIQUE constraint on (task_id, scheduled_at).
- [ ] Use `SELECT FOR UPDATE SKIP LOCKED` for contention-free task claiming.
- [ ] Design worker heartbeats with a TTL and a reaper service for dead workers.
- [ ] Model DAG edges as a separate table with an upstream/downstream task relationship.
- [ ] Run topological sort at DAG definition time to detect cycles.
- [ ] Implement singleton task locking using Redis SET NX with a compare-and-delete Lua script.
- [ ] Define a dead-letter queue for tasks that exhaust their retry budget.
- [ ] Set the trigger engine as a leader-elected singleton to prevent double-triggering.
- [ ] Instrument task duration as a histogram (P50/P90/P99 per task type).
- [ ] Alert on DLQ depth and trigger accuracy (task_start_delay_seconds).
