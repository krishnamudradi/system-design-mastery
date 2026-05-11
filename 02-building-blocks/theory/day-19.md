# Day 19 — Microservices Patterns

## Key Concepts

### Service Discovery

**Client-side discovery:**
```
Client → Service Registry (Consul/Eureka) → Gets instance list → Load balance locally
```
Client responsible for choosing instance.

**Server-side discovery:**
```
Client → Load Balancer → Service Registry → Routes to instance
```
Client unaware of instances.

**DNS-based (Kubernetes):** `order-service.default.svc.cluster.local` resolves to service ClusterIP.

### Circuit Breaker Pattern

States: Closed → Open → Half-Open

```
CLOSED: requests pass through, track failures
  → N failures in M seconds: go OPEN

OPEN: all requests fail fast (no real call), start timer
  → Timer expires: go HALF-OPEN

HALF-OPEN: let one test request through
  → Success: back to CLOSED
  → Failure: back to OPEN
```

**Libraries:** Netflix Hystrix (deprecated), Resilience4j, Polly (.NET)

### Bulkhead Pattern
Isolate failures to prevent them from cascading.

```
Without bulkhead: Service A → slow Service B → A's thread pool exhausted → A fails

With bulkhead:  
  Thread pool A: 10 threads for Service B calls (max)
  Thread pool B: 10 threads for Service C calls (max)
  → B slowness only exhausts pool A, not pool B
```

### Retry with Exponential Backoff + Jitter

```
Attempt 1: wait 1s
Attempt 2: wait 2s
Attempt 3: wait 4s
Attempt N: wait min(2^N, maxWait) + jitter(0..1s)

Jitter prevents thundering herd on retry
```

### Sidecar Pattern (Service Mesh)
Deploy a proxy container alongside each service pod. Proxy handles:
- Service discovery
- Load balancing
- TLS (mTLS)
- Circuit breaking
- Observability (traces, metrics)

**Examples:** Envoy (Istio/Linkerd), Dapr

### Saga Pattern (Distributed Transactions)

**Choreography Saga:**
```
OrderService emits OrderPlaced event
  → PaymentService charges, emits PaymentProcessed
    → InventoryService reserves, emits InventoryReserved
      → ShippingService schedules shipment

Compensation on failure:
  ShippingFailed → InventoryReleased → PaymentRefunded → OrderCancelled
```

**Orchestration Saga:**
```
SagaOrchestrator:
  1. Call PaymentService → success
  2. Call InventoryService → fail
  3. Call PaymentService/Refund (compensate)
  4. Mark order as failed
```

## Trade-offs

| Pattern | Pros | Cons |
|---------|------|------|
| Circuit Breaker | Prevent cascade failure | Complexity, state management |
| Bulkhead | Isolate failures | More thread pools to tune |
| Saga (choreography) | Loose coupling | Hard to visualize, debug |
| Saga (orchestration) | Visible flow | Central point of failure |
| Service Mesh | Cross-cutting concerns out of code | Operational complexity |

## Real-World Examples

- **Netflix**: Hystrix circuit breaker, Ribbon for client-side LB
- **Uber**: Micro-transaction sagas for trip payment flows
- **Amazon**: Orchestration sagas for order workflows (Step Functions)

## FAANG Interview Tips

- Circuit breaker is the answer to "how do you prevent cascade failures"
- Saga is the answer to "how do you handle distributed transactions without 2PC"
- Retry + jitter + circuit breaker: the holy trinity of resilient service calls
- Service mesh for larger deployments (50+ services) — below that, libraries like Polly/Resilience4j

## Practice Questions

1. Draw the state machine for a circuit breaker.
2. How does the bulkhead pattern differ from a circuit breaker?
3. Design a payment flow for e-commerce using the Saga pattern. Include compensating transactions.
4. When would you use orchestration saga vs choreography saga?
5. Service A calls B which calls C. C goes down. How do circuit breakers and bulkheads protect A?
