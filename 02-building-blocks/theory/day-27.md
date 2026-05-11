# Day 27 — Observability & OpenTelemetry

## Key Concepts

### Three Pillars of Observability

| Pillar | What it is | Tools |
|--------|-----------|-------|
| **Metrics** | Numeric measurements over time | Prometheus, Grafana, Datadog |
| **Logs** | Discrete events with context | ELK Stack, Loki, Splunk |
| **Traces** | Distributed request tracking | Jaeger, Zipkin, Tempo |

### Metrics

**Types:**
- **Counter**: Always increases (requests_total, errors_total)
- **Gauge**: Can go up or down (active_connections, memory_usage)
- **Histogram**: Distribution of values (request_duration_seconds{le="0.5"})
- **Summary**: Pre-calculated percentiles (request_duration_p99)

**RED Method (for services):**
- **R**ate: requests/second
- **E**rror rate: errors/second
- **D**uration: latency distribution (P50, P95, P99)

**USE Method (for resources):**
- **U**tilization: CPU, memory, disk %
- **S**aturation: queue depth, runqueue length
- **E**rrors: error rate

### Distributed Tracing

```
Request: client → API Gateway → OrderService → InventoryService → DB

Trace:
  TraceId: abc123
    Span 1: API Gateway (50ms)
      Span 2: OrderService (40ms)
        Span 3: InventoryService call (30ms)
          Span 4: DB query (25ms)
```

**Propagation headers:**
```
traceparent: 00-{traceId}-{spanId}-{flags}
```

### OpenTelemetry (OTel)
Vendor-neutral observability framework.

**Architecture:**
```
App SDK → OTel Collector → Backends (Jaeger, Prometheus, Datadog)
```

**Instrumentation:**
```csharp
// Auto-instrumentation for .NET (add package)
builder.Services.AddOpenTelemetry()
    .WithTracing(b => b.AddAspNetCoreInstrumentation().AddSqlClientInstrumentation())
    .WithMetrics(b => b.AddAspNetCoreInstrumentation());
```

### Structured Logging
```json
{
  "timestamp": "2024-01-15T10:30:00Z",
  "level": "ERROR",
  "service": "order-service",
  "traceId": "abc123",
  "userId": "user-456",
  "orderId": "order-789",
  "message": "Payment failed",
  "error": "InsufficientFunds",
  "duration_ms": 142
}
```

**Key principle:** Always include traceId — correlates logs with traces.

## Trade-offs

| Decision | Pros | Cons |
|----------|------|------|
| Prometheus | Pull model, K8s native | No long-term storage |
| Datadog | All-in-one | Expensive at scale |
| OTel SDK | Vendor-neutral | More setup |
| Sampling traces | Reduces volume | May miss rare errors |
| Full trace capture | Complete picture | Storage costs |

## Real-World Examples

- **Netflix**: Uses Atlas (custom metrics) + Zipkin for traces, Kibana for logs
- **Uber**: Jaeger (open-sourced their distributed tracing system)
- **Shopify**: Prometheus + Grafana dashboards per service team

## FAANG Interview Tips

- Mention SLO monitoring: alert when error rate > 1% or P99 > 500ms
- Distributed tracing is essential for microservices debugging — without it, you're flying blind
- Mention sampling: 100% trace capture is expensive; sample 1–10% (or 100% for errors)
- Centralized log aggregation with structured logs + traceId correlation = mandatory

## Practice Questions

1. Explain the three pillars of observability. When would you use each?
2. Design an alerting strategy for a payment service. What metrics and thresholds?
3. A request is slow but you can't reproduce it locally. What observability tools help?
4. How does distributed tracing work? Explain trace propagation between services.
5. Design the observability stack for a system with 50 microservices.
