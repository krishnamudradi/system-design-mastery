# Observability Cheatsheet

## Metrics vs Logs vs Traces

```
              ┌──────────────────────────────────────────────────────┐
              │                   OBSERVABILITY                      │
              │                                                      │
              │   ┌──────────┐   ┌──────────┐   ┌──────────────┐   │
              │   │ METRICS  │   │  LOGS    │   │   TRACES     │   │
              │   │          │   │          │   │              │   │
              │   │Aggregated│   │ Discrete │   │ Request path │   │
              │   │over time │   │ events   │   │ across svcs  │   │
              │   └──────────┘   └──────────┘   └──────────────┘   │
              └──────────────────────────────────────────────────────┘
```

| Pillar | What It Is | Answers | Tools |
|--------|-----------|---------|-------|
| **Metrics** | Numeric measurements aggregated over time | "Is the system healthy right now?" | Prometheus, CloudWatch, Datadog, Grafana |
| **Logs** | Timestamped discrete event records | "What exactly happened and when?" | ELK Stack, Loki, Splunk, CloudWatch Logs |
| **Traces** | End-to-end request journey across services | "Why is this request slow?" | Jaeger, Zipkin, Tempo, AWS X-Ray, Datadog APM |

**Rule:** Use metrics for alerting, logs for debugging, traces for latency investigation.

## RED Method (Services)

For every **service** you operate, track:

| Letter | Metric | Prometheus Example | Why |
|--------|--------|--------------------|-----|
| **R** — Rate | Requests per second | `rate(http_requests_total[1m])` | Is the service receiving traffic? |
| **E** — Errors | Error rate (%) | `rate(http_requests_total{status=~"5.."}[1m])` | Is the service failing? |
| **D** — Duration | Request latency distribution | `histogram_quantile(0.99, rate(http_request_duration_seconds_bucket[5m]))` | Is the service slow? |

**Use RED for:** API services, microservices, serverless functions — anything that handles requests.

## USE Method (Resources)

For every **resource** (CPU, memory, disk, network card, thread pool):

| Letter | Metric | Example | Why |
|--------|--------|---------|-----|
| **U** — Utilization | % time resource is busy | CPU: `1 - rate(node_cpu_seconds_total{mode="idle"}[5m])` | How loaded is it? |
| **S** — Saturation | Amount of work queued | Run queue length, TCP accept queue depth | Is it overloaded? |
| **E** — Errors | Hard/soft errors | NIC CRC errors, kernel OOM kills | Is it failing? |

**Use USE for:** Servers, containers, databases, load balancers, thread pools, connection pools.

## SLI / SLO / SLA Definitions

| Term | Full Name | Definition | Example |
|------|-----------|-----------|---------|
| **SLI** | Service Level Indicator | The metric you measure to assess service health | 99th percentile latency; availability (successful requests / total) |
| **SLO** | Service Level Objective | Internal target for an SLI (aspirational but binding for engineering) | p99 latency < 200ms; 99.9% availability per 30-day window |
| **SLA** | Service Level Agreement | Legal/contractual commitment to customers; breach has financial penalty | 99.9% uptime guaranteed; credits if breached |
| **Error Budget** | Allowable downtime/error margin | `1 - SLO` expressed as allowed failures | 99.9% SLO = 0.1% error budget = 43.8 min/month downtime |

### SLI Categories
```
Availability:   successful_requests / total_requests
Latency:        % requests served < X ms (e.g., 95% < 100ms, 99% < 500ms)
Throughput:     successful requests per second
Freshness:      age of data (for pipelines/caches)
Correctness:    % responses with correct data (requires golden signal or synthetic probe)
Durability:     % data successfully retained (for storage services)
```

## Error Budget Formula

```
Error Budget = (1 − SLO target) × measurement window duration

Example — 99.9% monthly SLO:
  Error Budget = (1 − 0.999) × 43,800 minutes/month
               = 0.001 × 43,800
               = 43.8 minutes/month of acceptable downtime

Remaining Error Budget = Error Budget − Downtime consumed so far

When error budget is exhausted:
  → Engineering freezes feature work
  → Focus 100% on reliability
  → Postmortems required before resuming feature development
```

## Prometheus Metric Types

| Type | Description | Example Use | Key Functions |
|------|-------------|-------------|---------------|
| **Counter** | Monotonically increasing; resets on restart | Total HTTP requests, total errors, bytes sent | `rate()`, `increase()` |
| **Gauge** | Can go up or down; current state | Active connections, memory usage, queue depth | `avg_over_time()`, direct value |
| **Histogram** | Samples observations into configurable buckets | Request duration, response size | `histogram_quantile()`, `rate(bucket)` |
| **Summary** | Pre-calculated quantiles client-side | Same as histogram but quantiles fixed at instrument time | `quantile` label, harder to aggregate across instances |

### When to Use Histogram vs Summary

| Criterion | Histogram | Summary |
|-----------|-----------|---------|
| **Quantile accuracy** | Approximate (bucket-dependent) | Exact (per-instance) |
| **Aggregation across instances** | Yes (`histogram_quantile` on sum) | No (cannot safely sum quantiles) |
| **CPU cost** | Low (server-side calc) | Higher (client-side streaming quantile) |
| **Recommendation** | Default choice | Only when exact quantile required on single instance |

```promql
-- p99 latency across all service instances:
histogram_quantile(0.99,
  sum by (le) (rate(http_request_duration_seconds_bucket[5m]))
)
```

## Log Levels Best Practices

| Level | Numeric | Use For | Example |
|-------|---------|---------|---------|
| **FATAL / CRITICAL** | 50+ | App cannot continue; immediate page | OOM kill, unrecoverable data corruption |
| **ERROR** | 40 | Unexpected error requiring human action | DB connection failed, unhandled exception |
| **WARN** | 30 | Potential problem; app continues | Retry succeeded after 2 attempts, deprecated API used |
| **INFO** | 20 | Normal business-significant events | User login, order placed, service started |
| **DEBUG** | 10 | Developer diagnostic information | SQL queries, function entry/exit, variable values |
| **TRACE** | 5 | Very granular step-by-step | Loop iterations, byte-level parsing |

**Production guidance:**
- Set default level to INFO; DEBUG only in dev or targeted troubleshooting
- Structured JSON logs (not free-text) — enables querying, alerting
- Include: timestamp (ISO 8601 UTC), level, service name, trace_id, request_id, message
- Never log: passwords, tokens, PII, credit card numbers (mask or exclude)

### Structured Log Example
```json
{
  "timestamp": "2024-01-15T10:30:45.123Z",
  "level": "ERROR",
  "service": "payment-service",
  "version": "2.1.4",
  "trace_id": "4bf92f3577b34da6a3ce929d0e0e4736",
  "span_id": "00f067aa0ba902b7",
  "request_id": "req-abc-123",
  "message": "Payment gateway timeout",
  "error": {
    "type": "TimeoutException",
    "message": "Gateway did not respond within 3000ms"
  },
  "context": {
    "order_id": "ord-999",
    "amount_cents": 4999,
    "gateway": "stripe"
  }
}
```

## Distributed Trace Anatomy

```
Trace (trace_id: abc123)
│
├── Span: API Gateway          [0ms ─────────────────────────────── 250ms]
│     operation: POST /orders
│     service: api-gateway
│
├──── Span: Order Service      [5ms ─────────────────────────── 230ms]
│       operation: createOrder
│       service: order-service
│
├──────── Span: DB Insert       [10ms ──── 35ms]
│           operation: INSERT orders
│           db.type: postgresql
│
└──────── Span: Payment Service [40ms ─────────────────── 215ms]
            operation: chargeCard
            service: payment-service
            http.status_code: 200
```

| Concept | Definition |
|---------|-----------|
| **Trace** | Complete journey of a single request across all services; identified by `trace_id` |
| **Span** | Single unit of work within a trace; has start time, duration, operation name, service |
| **Parent Span** | The span that caused the child span (forms a tree) |
| **Root Span** | Entry point span; no parent |
| **Span Tags** | Key-value metadata attached to a span (e.g., `http.method`, `db.statement`) |
| **Span Logs / Events** | Timestamped events within a span (e.g., retry attempt, cache miss) |
| **Baggage** | Key-value data propagated across the entire trace (e.g., `user_id`, `tenant_id`); use sparingly |
| **Context Propagation** | Mechanism for passing trace_id + span_id across service boundaries (W3C Trace Context header) |
| **Sampling** | Recording only a fraction of traces to control storage cost (head-based vs tail-based) |

### W3C Trace Context Headers
```
traceparent: 00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01
             ^^ ^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^ ^^^^^^^^^^^^^^^^ ^^
             ver         trace-id (128-bit)       parent-span-id   flags (01=sampled)

tracestate:  vendor=value (optional, vendor-specific)
```

## Alerting Anti-Patterns

| Anti-Pattern | Problem | Fix |
|-------------|---------|-----|
| **Alert on every error** | Alert fatigue; on-call ignores pages | Alert on error rate (%), not raw count; require sustained threshold |
| **Alert on symptoms, not causes** | Multiple redundant alerts for one root cause | Alert on user-visible SLIs (latency, availability), not internal metrics |
| **Missing runbook** | On-call doesn't know what to do at 3 AM | Every alert links to a runbook with diagnosis steps + common fixes |
| **Ticket-level alerts paging on-call** | Low-urgency issues cause burnout | Separate P1 (page) from P2 (ticket) from P3 (dashboard only) |
| **Flapping alerts** | Alert fires + resolves repeatedly | Require N consecutive breaches; add `for: 5m` duration in Prometheus |
| **Too many dashboards** | Nobody looks at them | Build one canonical service health dashboard; rest are drill-downs |
| **Ignoring error budget** | Reliability declining unnoticed | Alert when error budget burn rate is 2x or 10x normal |

### Error Budget Burn Rate Alerts (Recommended)
```
Fast burn (1h window):   burn_rate > 14.4x  → Page immediately (consuming 2% budget in 1h)
Slow burn (6h window):   burn_rate > 6x     → Page (consuming 5% budget in 6h)
Gradual (3d window):     burn_rate > 1x     → Ticket (on track to exhaust budget by month end)
```
