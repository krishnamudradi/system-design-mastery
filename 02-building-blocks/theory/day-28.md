# Day 28 — Fault Tolerance & Chaos Engineering

## Key Concepts

### Failure Is Inevitable
At scale:
- 1,000 servers → ~1 disk failure/day
- 10,000 servers → ~1 node failure/hour
- Cross-DC network → partition every few months

**Design for failure, not against it.**

### Fault Tolerance Patterns

**Timeout:**
```
Every outbound call MUST have a timeout
No timeout → request hangs → thread pool exhaustion → service failure
Recommended: P99 latency + buffer (e.g., P99=200ms → timeout=500ms)
```

**Retry with backoff:**
```
Attempt 1: immediate
Attempt 2: wait 1s
Attempt 3: wait 2s
Attempt 4: wait 4s + jitter
Max attempts: 3–5
Only retry: idempotent operations, specific errors (5xx, not 4xx)
```

**Circuit Breaker:** (see Day 19)
```
Closed → Open → Half-Open
```

**Fallback / Graceful Degradation:**
```
Primary: real-time recommendation engine
Fallback: show cached popular items (stale but available)
Result: user sees something, not an error page
```

**Bulkhead:** Isolate resources per downstream dependency (Day 19).

**Hedged Requests:**
```
Send same request to 2 servers simultaneously
Return whichever responds first, cancel the other
Used by: Google (reduces tail latency by ~40%)
```

### Chaos Engineering
Deliberately inject failures to test system resilience.

**Chaos Monkey principles (Netflix):**
1. Define steady state (normal behavior metrics)
2. Hypothesize: "System will maintain steady state even if X fails"
3. Introduce chaos: kill nodes, inject latency, drop packets
4. Compare: steady state maintained? → resilience confirmed

**Common chaos experiments:**
| Experiment | Tests |
|------------|-------|
| Kill random pod | Auto-recovery, replica handling |
| Inject 500ms latency | Timeout handling, circuit breakers |
| Fill disk to 100% | Error handling, fallbacks |
| Partition network | Split-brain handling, partition tolerance |
| Saturate CPU | Graceful degradation under load |

**Tools:** Chaos Monkey (Netflix), Gremlin, LitmusChaos (K8s), AWS Fault Injection Simulator

### SRE Principles

| Concept | Description |
|---------|-------------|
| **Error Budget** | 1 - SLO. Used up = freeze deploys |
| **Toil** | Manual, repetitive ops work. Automate it |
| **Blameless Post-mortem** | Focus on system, not people |
| **SLI/SLO/SLA** | Measure → target → contract |

## Trade-offs

| Decision | Pros | Cons |
|----------|------|------|
| Aggressive timeouts | Fail fast, free resources | May kill slow-but-valid requests |
| Generous timeouts | Complete slow requests | Thread pool exhaustion risk |
| Retry on failure | Better success rate | May amplify load on struggling service |
| No retry | Simple | Failed requests fail permanently |
| Graceful degradation | User experience maintained | Stale/incomplete data |

## Real-World Examples

- **Netflix**: Chaos Monkey runs in production, kills random EC2 instances
- **Google**: Hedged requests reduce tail latency in BigTable, GFS
- **Amazon**: "Everything fails all the time" — built S3 for extreme durability
- **Stripe**: Canary deployments + automated rollback on error rate spike

## FAANG Interview Tips

- Every external call: timeout + retry + circuit breaker — name all three
- Graceful degradation shows maturity: "If the recommendation service is down, show most popular items"
- Chaos engineering shows you think in systems: "We'd run chaos experiments to validate our failover"
- Mention that retries must be idempotent — don't retry non-idempotent operations blindly

## Practice Questions

1. A service makes 3 downstream calls. One is slow. How do you prevent it from taking down your service?
2. Explain hedged requests. When would you use them?
3. Design a chaos engineering experiment for a payment service. What do you test?
4. What is an error budget? How does it influence deployment decisions?
5. A service has no timeouts and calls a slow dependency. Walk through the failure cascade.
