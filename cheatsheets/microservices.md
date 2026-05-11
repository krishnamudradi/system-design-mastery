# Microservices Cheatsheet

## Service Decomposition Principles

| Principle | Description | Rule of Thumb |
|-----------|-------------|---------------|
| **Single Responsibility** | One service owns one business capability end-to-end | Can a single small team own and deploy it independently? |
| **Domain-Driven Design** | Align services to bounded contexts (DDD) | One bounded context = one (or a few) service(s) |
| **Loose Coupling** | Services communicate via stable interfaces; no shared DB | Changing service A should not require changing service B |
| **High Cohesion** | Related functionality lives together | Data and logic that change together stay together |
| **Database per Service** | Each service owns its data store exclusively | No direct DB queries across service boundaries |
| **Right-size** | Avoid nano-services and macro-services | If a service needs < 1 engineer or > 5 engineers it may be wrong-sized |

### Decomposition Strategies
```
By Business Capability: Order, Payment, Inventory, Shipping, Notification
By Subdomain (DDD):     Core domain / Supporting subdomain / Generic subdomain
By Verb (Action):       ProcessPayment, SendEmail, GenerateReport
By Data Entity:         UserService, ProductService (risky — leads to CRUD services)
Strangler Fig Pattern:  Incrementally extract features from a monolith around a façade
```

## Saga vs 2PC (Two-Phase Commit)

| Feature | Saga | 2PC |
|---------|------|-----|
| **Type** | Distributed pattern (no coordinator) | Distributed protocol (coordinator) |
| **Consistency** | Eventual consistency | Strong consistency |
| **Availability** | High (no blocking) | Lower (coordinator blocks participants) |
| **Latency** | Higher (async steps) | Lower for happy path; higher under failures |
| **Failure handling** | Compensating transactions | Rollback coordinated by coordinator |
| **SPOF** | None | Coordinator is SPOF |
| **Use when** | Long-running business transactions, microservices | Short DB transactions, same datacenter, tolerate blocking |

### Saga Variants
```
Choreography (Event-driven):
  OrderService → order.created event
      PaymentService → payment.processed event
          InventoryService → inventory.reserved event
  Failure: each service publishes compensating event upstream

Orchestration (Command-driven):
  SagaOrchestrator → commands each service
      → on failure: sends compensating commands in reverse order
  Easier to visualize; orchestrator becomes bottleneck
```

## Circuit Breaker States

```
         ┌──────────────────────────────────────────────────────────┐
         │                                                          │
         ▼                                                          │
    ┌─────────┐  failure threshold exceeded  ┌──────────┐          │
    │ CLOSED  │ ─────────────────────────→  │   OPEN   │          │
    │(normal) │                              │(blocking)│          │
    └─────────┘                              └──────────┘          │
         ▲                                        │                │
         │                                        │ timeout        │
         │                                        ▼                │
         │                               ┌──────────────┐         │
         │ probe request succeeds        │ HALF-OPEN    │         │
         └────────────────────────────── │ (testing)    │ ────────┘
                                         └──────────────┘
                                          probe request fails → back to OPEN
```

| State | Behavior | Transition |
|-------|----------|-----------|
| **Closed** | All requests pass through; failure counter increments | → Open when failures ≥ threshold (e.g., 5 in 10s) |
| **Open** | All requests immediately fail (fast fail); no calls to downstream | → Half-Open after reset timeout (e.g., 30s) |
| **Half-Open** | Limited probe requests allowed through | → Closed if probe succeeds; → Open if probe fails |

**Libraries:** Polly (.NET), Resilience4j (Java), Hystrix (deprecated), opossum (Node.js)

## Service Mesh Key Concepts

| Concept | Description |
|---------|-------------|
| **Data Plane** | Sidecar proxies (Envoy) handling all network traffic between services |
| **Control Plane** | Istio / Linkerd management layer; pushes config to data plane |
| **Sidecar Proxy** | Envoy container co-located in same pod; intercepts all inbound/outbound traffic |
| **mTLS** | Mutual TLS: both sides present certificates; service mesh provisions/rotates certs automatically |
| **Traffic Management** | Fine-grained routing rules (canary, A/B, traffic splitting, retries, timeouts) |
| **Observability** | Automatic telemetry: traces, metrics, access logs — no app code changes |
| **Service Discovery** | Sidecar queries control plane for upstream endpoints (replaces client-side discovery) |
| **Rate Limiting** | Envoy-level rate limits without app changes |

### Envoy Filter Chain (simplified)
```
Inbound request → Listener → Filter Chain → Router Filter → Cluster → Upstream
                              ↑ Auth, rate limit, metrics, tracing injected here
```

## Sidecar Pattern

```
Pod
├── Application Container (your service)
└── Sidecar Container (Envoy proxy)
        ↑ iptables rules redirect all traffic through sidecar
        ↑ Handles: mTLS, retries, circuit breaking, tracing, metrics
```

**Other sidecar uses:** log shipping (Fluentd), secrets injection (Vault agent), config sync

## 12-Factor App Quick Reference

| # | Factor | One-liner |
|---|--------|-----------|
| 1 | **Codebase** | One repo, many deploys |
| 2 | **Dependencies** | Explicitly declare and isolate dependencies |
| 3 | **Config** | Store config in environment, not code |
| 4 | **Backing services** | Treat DB, cache, queue as attached resources |
| 5 | **Build/Release/Run** | Strict separation of build, release, run stages |
| 6 | **Processes** | Execute as stateless, share-nothing processes |
| 7 | **Port binding** | Export services via port binding (no app server) |
| 8 | **Concurrency** | Scale out via the process model |
| 9 | **Disposability** | Fast startup, graceful shutdown |
| 10 | **Dev/prod parity** | Keep dev, staging, production as similar as possible |
| 11 | **Logs** | Treat logs as event streams (stdout/stderr) |
| 12 | **Admin processes** | Run admin tasks as one-off processes |

## Container Orchestration Vocabulary (Kubernetes)

| Term | Definition |
|------|-----------|
| **Pod** | Smallest deployable unit; 1+ containers sharing network/storage |
| **Deployment** | Desired state spec for Pods; manages rolling updates and rollbacks |
| **ReplicaSet** | Ensures N pod replicas are running; usually managed by Deployment |
| **Service** | Stable virtual IP + DNS for a set of Pods; types: ClusterIP, NodePort, LoadBalancer |
| **Ingress** | L7 HTTP routing rules to Services; backed by Ingress Controller (Nginx, Traefik) |
| **ConfigMap** | Non-sensitive config data injected into Pods as env vars or files |
| **Secret** | Sensitive config (base64-encoded); use external secrets operator in production |
| **Namespace** | Virtual cluster for resource isolation within a cluster |
| **DaemonSet** | Ensures one Pod per node (log agents, monitoring agents) |
| **StatefulSet** | Ordered, stable Pod identity for stateful apps (databases) |
| **HPA** | Horizontal Pod Autoscaler: scales replica count based on CPU/custom metrics |
| **PVC / PV** | PersistentVolumeClaim / PersistentVolume: storage abstraction for stateful Pods |
| **CRD** | Custom Resource Definition: extend Kubernetes API with domain objects |

## Health Check Patterns

| Pattern | Endpoint | What It Checks | Kubernetes Use |
|---------|----------|----------------|---------------|
| **Liveness probe** | `GET /healthz/live` | Is the process alive? (not deadlocked) | kubelet restarts pod if this fails |
| **Readiness probe** | `GET /healthz/ready` | Is the app ready to serve traffic? (DB connected, cache warm) | kubelet removes pod from Service endpoints if this fails |
| **Startup probe** | `GET /healthz/startup` | Has the app finished starting? | Delays liveness checks for slow-starting apps |

### Liveness vs Readiness Decision
```
App deadlocked / stuck in infinite loop?          → Liveness fails → pod restarts
App healthy but DB is temporarily unreachable?    → Readiness fails → pod removed from LB rotation
App starting up (loading ML model, migrations)?   → Startup probe delays liveness kills
```

### Health Check Response
```json
{
  "status": "healthy",
  "checks": {
    "database": { "status": "healthy", "latency_ms": 2 },
    "cache":    { "status": "healthy", "latency_ms": 0 },
    "downstream_api": { "status": "degraded", "latency_ms": 450 }
  },
  "version": "1.4.2",
  "uptime_seconds": 86423
}
```
