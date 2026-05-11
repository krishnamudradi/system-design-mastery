# Day 8 — Monolith to Microservices

## Key Concepts

### Monolith Architecture
Single deployable unit containing all functionality.

**Types:**
- **Modular monolith**: Well-structured internally, still single deployable
- **Distributed monolith** (anti-pattern): Services deployed separately but tightly coupled

**Monolith advantages:**
- Simple to develop, test, deploy
- No network latency between components
- Easier debugging (single process)
- Strong consistency (single DB)

### Microservices Architecture
Collection of small, independently deployable services, each owning its data.

**Principles:**
1. Single responsibility per service
2. Each service owns its database (no shared DB)
3. Services communicate over network (REST, gRPC, events)
4. Independent deployment lifecycle

### Service Decomposition Strategies

| Strategy | How | Example |
|----------|-----|---------|
| **By business domain** | Domain-Driven Design bounded contexts | OrderService, UserService, InventoryService |
| **By team** | Conway's Law — services mirror org structure | Platform, Commerce, Analytics teams |
| **By data** | Group by data ownership | UserDB → UserService |
| **Strangler Fig** | Gradually route traffic from monolith to new services | Replace feature by feature |

### Microservices Challenges

| Challenge | Solution |
|-----------|----------|
| Network calls fail | Circuit breakers, retries, timeouts |
| Distributed transactions | Saga pattern, eventual consistency |
| Service discovery | Service mesh (Istio), Consul, Kubernetes DNS |
| Data consistency | Events + eventual consistency |
| Testing | Contract testing (Pact), integration tests |
| Observability | Distributed tracing (Jaeger, Zipkin), correlation IDs |

### When to Use Microservices

**Do use when:**
- Different components need different scaling
- Multiple teams working in parallel
- Different tech stacks needed per component
- Failure isolation is critical

**Don't use when:**
- Small team (< 10 engineers)
- Early stage / unclear domain
- Low traffic (premature optimization)
- Team lacks DevOps maturity

## Trade-offs

| Aspect | Monolith | Microservices |
|--------|----------|---------------|
| Development speed | Fast initially | Slower (distributed system overhead) |
| Deployment | Simple | Complex (K8s, CI/CD per service) |
| Scaling | All-or-nothing | Per-service scaling |
| Consistency | Strong | Eventual (distributed) |
| Debugging | Easy (single process) | Hard (distributed tracing) |
| Team autonomy | Low | High |
| Latency | None (in-process) | Network overhead |

## Real-World Examples

- **Amazon**: Started as monolith in 1995, migrated to microservices 2001-2006 (Bezos API mandate)
- **Netflix**: 700+ microservices, pioneered Chaos Engineering to test resilience
- **Shopify**: Chose modular monolith over microservices — "boring technology" philosophy
- **Uber**: Migrated from monolith → microservices → domain-oriented microservice architecture (DOMA)

## FAANG Interview Tips

- "Strangler Fig pattern" is the gold standard for monolith → microservices migration
- Conway's Law: *"Organizations design systems that mirror their own communication structure"*
- Mention service mesh for cross-cutting concerns (auth, observability, retries) without code changes
- Each microservice should be small enough for one team to own

## Practice Questions

1. When would you choose a monolith over microservices? What signals indicate it's time to decompose?
2. How do you handle distributed transactions in a microservices architecture?
3. Service A calls Service B, which calls Service C. Service C is slow. What happens? How do you protect against it?
4. How do you implement the Strangler Fig pattern for migrating a monolith?
5. Design the service decomposition for an e-commerce platform. What are your bounded contexts?
