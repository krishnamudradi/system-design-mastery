// =============================================================================
// DelayedJobQueue — System Design Concept: Async Processing
// -----------------------------------------------------------------------------
// A delayed/priority job queue decouples producers from consumers and allows
// jobs to be scheduled for future execution. Production systems (Celery, Sidekiq,
// AWS SQS) use persistent storage (Redis, RabbitMQ, SQS) so jobs survive crashes.
//
// Key interview trade-offs:
//   • At-least-once vs exactly-once — idempotent job handlers are essential
//   • Pull (workers poll) vs push (broker pushes) — pull gives natural back-pressure
//   • Dead-letter queue — failed jobs must not be silently dropped
//   • Retry with exponential backoff — avoids thundering herd on transient errors
// =============================================================================

using System.Collections.Generic;

// ── Enums ─────────────────────────────────────────────────────────────────────

enum JobPriority { Critical = 0, High = 1, Normal = 2, Low = 3 }

enum JobStatus { Pending, Running, Completed, Failed, DeadLettered }

// ── Domain model ──────────────────────────────────────────────────────────────

sealed class Job
{
    public string         Id          { get; } = Guid.NewGuid().ToString("N")[..8];
    public string         Name        { get; init; } = "";
    public JobPriority    Priority    { get; init; } = JobPriority.Normal;
    public JobStatus      Status      { get; set;  } = JobStatus.Pending;
    public DateTimeOffset ScheduledAt { get; set;  } = DateTimeOffset.UtcNow;
    public int            Attempts    { get; set;  } = 0;
    public int            MaxAttempts { get; init; } = 3;
    public string?        ErrorDetail { get; set;  }

    /// <summary>Simulated work — throws randomly to exercise retry logic.</summary>
    public Action Execute { get; init; } = () => { };
}

// ── Queue ─────────────────────────────────────────────────────────────────────

sealed class DelayedJobQueue
{
    // PriorityQueue<TElement, TPriority>: lower priority value = dequeued first.
    // Secondary sort key is ScheduledAt so equal-priority jobs run in FIFO order.
    private readonly PriorityQueue<Job, (int priority, DateTimeOffset scheduledAt)> _queue = new();
    private readonly List<Job> _deadLetterQueue = [];
    private readonly object _lock = new();

    public int PendingCount   { get { lock (_lock) return _queue.Count; } }
    public int DeadLetterCount => _deadLetterQueue.Count;

    public void Enqueue(Job job)
    {
        lock (_lock)
            _queue.Enqueue(job, ((int)job.Priority, job.ScheduledAt));

        Console.WriteLine($"[ENQUEUE] {job.Id} name={job.Name} priority={job.Priority} " +
                          $"scheduledAt={job.ScheduledAt:HH:mm:ss.fff}");
    }

    /// <summary>
    /// Dequeue and execute the next due job.
    /// Retries up to <see cref="Job.MaxAttempts"/> times with exponential backoff.
    /// Moves permanently failed jobs to the dead-letter queue.
    /// </summary>
    public void ProcessNext()
    {
        Job? job;
        lock (_lock)
        {
            if (_queue.Count == 0) return;

            // Only dequeue jobs whose scheduled time has arrived.
            // TODO: In production, a separate dispatcher loop checks ScheduledAt
            //       and only enqueues to the worker queue when the time is due.
            _queue.TryPeek(out _, out var priority);
            if (priority.scheduledAt > DateTimeOffset.UtcNow)
            {
                Console.WriteLine($"[SKIP]    Next job not due until {priority.scheduledAt:HH:mm:ss.fff}");
                return;
            }

            job = _queue.Dequeue();
        }

        job.Status   = JobStatus.Running;
        job.Attempts++;

        Console.WriteLine($"[RUN]     {job.Id} name={job.Name} attempt={job.Attempts}/{job.MaxAttempts}");

        try
        {
            job.Execute();
            job.Status = JobStatus.Completed;
            Console.WriteLine($"[DONE]    {job.Id} completed.");
        }
        catch (Exception ex)
        {
            job.ErrorDetail = ex.Message;
            Console.WriteLine($"[FAIL]    {job.Id} error: {ex.Message}");

            if (job.Attempts < job.MaxAttempts)
            {
                // Exponential backoff: reschedule with delay 2^attempt seconds.
                // TODO: In production use SQS VisibilityTimeout or RabbitMQ requeue delay.
                var delay = TimeSpan.FromMilliseconds(Math.Pow(2, job.Attempts) * 100);
                job.ScheduledAt = DateTimeOffset.UtcNow + delay; // mutable for demo
                job.Status      = JobStatus.Pending;
                Console.WriteLine($"[RETRY]   {job.Id} rescheduled in {delay.TotalMilliseconds}ms " +
                                  $"(attempt {job.Attempts}/{job.MaxAttempts})");
                lock (_lock)
                    _queue.Enqueue(job, ((int)job.Priority, job.ScheduledAt));
            }
            else
            {
                job.Status = JobStatus.DeadLettered;
                _deadLetterQueue.Add(job);
                Console.WriteLine($"[DLQ]     {job.Id} moved to dead-letter queue after {job.Attempts} attempts.");
            }
        }
    }

    public void PrintDeadLetterQueue()
    {
        Console.WriteLine($"\n--- Dead-Letter Queue ({_deadLetterQueue.Count} jobs) ---");
        foreach (var j in _deadLetterQueue)
            Console.WriteLine($"  {j.Id} name={j.Name} error='{j.ErrorDetail}' attempts={j.Attempts}");
    }
}

// ── Demo ──────────────────────────────────────────────────────────────────────

static class Program
{
    static void Main()
    {
        Console.WriteLine("=== Delayed Job Queue Demo ===\n");

        var queue = new DelayedJobQueue();
        var rng   = new Random(42);

        // Enqueue a mix of priorities and reliability characteristics.
        queue.Enqueue(new Job
        {
            Name        = "SendWelcomeEmail",
            Priority    = JobPriority.High,
            MaxAttempts = 3,
            Execute     = () => Console.WriteLine("        → email sent"),
        });

        queue.Enqueue(new Job
        {
            Name        = "ResizeProfilePhoto",
            Priority    = JobPriority.Low,
            MaxAttempts = 2,
            Execute     = () => Console.WriteLine("        → photo resized"),
        });

        queue.Enqueue(new Job
        {
            Name        = "ChargeSubscription",
            Priority    = JobPriority.Critical,
            MaxAttempts = 3,
            Execute     = () =>
            {
                // Always fails to demonstrate DLQ path.
                throw new Exception("payment gateway timeout");
            },
        });

        queue.Enqueue(new Job
        {
            Name        = "GenerateReport",
            Priority    = JobPriority.Normal,
            ScheduledAt = DateTimeOffset.UtcNow.AddMilliseconds(500), // deferred
            MaxAttempts = 1,
            Execute     = () => Console.WriteLine("        → report generated"),
        });

        Console.WriteLine($"\nPending: {queue.PendingCount}\n");

        // Process loop — runs until queue is empty or all remaining jobs are deferred.
        int iterations = 0;
        while (queue.PendingCount > 0 && iterations++ < 20)
        {
            queue.ProcessNext();
            Thread.Sleep(150); // simulate worker polling interval
        }

        queue.PrintDeadLetterQueue();
    }
}
