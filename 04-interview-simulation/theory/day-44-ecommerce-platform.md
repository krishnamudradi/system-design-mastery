# Day 44 — E-Commerce Platform

## Key Concepts
- Product catalog (read-heavy, cacheable) vs inventory (write-heavy, consistency-critical)
- Order lifecycle: cart → checkout → payment → fulfillment → delivery
- Optimistic vs pessimistic locking for inventory reservation
- Flash sale / high-concurrency checkout patterns
- Search (Elasticsearch) vs browse (DB + cache)

## Architecture Notes
```
Browser → API Gateway → [Catalog Service | Cart Service | Order Service]
                               ↓                              ↓
                          Redis Cache               PostgreSQL + Saga
                               ↓
                       Elasticsearch (search)    Payment Service (Stripe)
                                                       ↓
                                               Notification Service
```
- Catalog: cache aggressively (Redis TTL 5 min), invalidate on update
- Inventory: use DB row-level lock or Redis atomic DECR with Lua script
- Orders: saga pattern (reserve → charge → confirm; compensate on failure)

## Trade-offs

| Approach A — Monolith with shared DB | Approach B — Microservices with Saga |
|---|---|
| Simple transactions (ACID) | Independent scaling per service |
| Hard to scale catalog vs order separately | Complex distributed transactions |
| Fast to build initially | Resilient to partial failures |
| Prefer for MVP | Prefer for >10 services or high scale |

## RANCS Walkthrough
- **R** — Browse catalog, add to cart, checkout, pay, track order; 100K DAU, 1K orders/min peak
- **A** — Gateway → Catalog/Cart/Order/Payment/Notification services; async events via Kafka
- **N** — 1K orders/min = 17/sec writes; catalog: 10K reads/sec → Redis essential
- **C** — API GW, Catalog, Inventory, Cart (Redis), Order (Postgres), Payment, Notification, Search
- **S** — Shard orders by user_id; read replicas for catalog; CDN for product images

## Mistakes to Avoid
- Overselling inventory (no atomic decrement)
- Synchronous payment blocking the checkout flow
- No idempotency on payment → double charge
- Skipping cart TTL → stale carts consuming memory
- Indexing everything in Elasticsearch → slow writes

## Reflection
> Flash sales expose every weak point. Test with: What happens if 50K users hit checkout simultaneously for 1 item? Your answer reveals whether you've thought about queuing, atomic ops, and graceful degradation.
