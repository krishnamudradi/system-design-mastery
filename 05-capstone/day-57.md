# Day 57 — Capstone Design Challenge 1: Multi-Region E-Commerce Platform

> **Challenge type:** Full-system design  
> **Difficulty:** Staff/Principal Engineer level  
> **Time allowed:** 60 minutes (self-timed)  
> **Prerequisite modules:** 01 Foundations, 02 Building Blocks, 03 Design Heavy

---

## Problem Statement

Design a globally distributed e-commerce platform similar to Amazon.com. The system must support product catalog browsing, inventory management, order placement, payment processing, personalized search, and product recommendations. It must serve customers across North America, Europe, and Asia-Pacific with low latency and high availability.

---

## Step 1: Requirements Clarification (RANCS — R)

### Functional Requirements

- **Product Catalog:** Browse, search, and filter millions of products with images, descriptions, and pricing.
- **Inventory Management:** Real-time (or near-real-time) inventory levels. Prevent overselling.
- **Order Management:** Place orders, track status (pending → confirmed → shipped → delivered), cancel/return.
- **Payment Processing:** Accept cards, digital wallets. Handle failures, retries, idempotency.
- **Search:** Full-text + faceted search (category, price range, brand, rating). Autocomplete.
- **Recommendations:** Personalized product recommendations on homepage, PDP, and cart.
- **CDN / Assets:** Product images, static assets served from edge.

### Non-Functional Requirements (NFRs)

| NFR | Target |
|-----|--------|
| Availability | 99.99% (52 min/year downtime) |
| Read latency (P99) | < 100ms for catalog/search |
| Write latency (P99) | < 500ms for order placement |
| Throughput (peak) | 500K QPS reads, 50K QPS writes |
| Data durability | Zero data loss for orders/payments |
| Consistency | Strong for inventory/orders; Eventual for catalog/recommendations |
| Geo-coverage | NA, EU, APAC — active-active or active-passive |
| Compliance | PCI-DSS (payments), GDPR (EU users) |

### Scale Estimates (Napkin Math)

```
DAU = 50 million users
Peak multiplier = 5x (Black Friday / sale events)

Product catalog:    200 million SKUs, avg 5 KB metadata + 500 KB images
Active listings:    ~10 million at any time

Read QPS (avg):     50M * 20 reads/day / 86,400 = ~11,500 QPS
Read QPS (peak):    11,500 * 5 = ~57,500 QPS
Write QPS (avg):    50M * 2 writes/day / 86,400 = ~1,150 QPS
Write QPS (peak):   1,150 * 5 = ~5,750 QPS

Orders/day:         5M orders/day = ~58 orders/sec (avg), ~290/sec peak
Storage (catalog):  200M SKUs * 5 KB = 1 TB metadata
Storage (images):   200M * 500 KB = 100 TB (object store + CDN)
Storage (orders):   5M/day * 1 KB * 365 days * 5 years = ~9 TB
```

---

## Step 2: API Design (RANCS — A)

### Catalog Service

```
GET  /v1/products/{productId}             → ProductDetail
GET  /v1/products?category=X&page=N      → ProductList
GET  /v1/products/search?q=Y&filters=Z   → SearchResults (delegated to Search Service)
```

### Inventory Service

```
GET  /v1/inventory/{productId}            → { available: int, reserved: int }
POST /v1/inventory/{productId}/reserve    → ReservationToken (idempotency via orderId header)
POST /v1/inventory/{productId}/confirm    → (after payment success)
POST /v1/inventory/{productId}/release    → (on cancel/timeout)
```

### Order Service

```
POST /v1/orders                           → OrderId (201 Created)
GET  /v1/orders/{orderId}                 → OrderDetail
GET  /v1/orders?userId=X                  → OrderList
PUT  /v1/orders/{orderId}/cancel          → (if eligible)
```

### Payment Service

```
POST /v1/payments                         → { paymentId, status } — idempotent via orderId
GET  /v1/payments/{paymentId}             → PaymentDetail
POST /v1/payments/{paymentId}/refund      → RefundDetail
```

### Search Service

```
GET  /v1/search?q=Y&category=Z&minPrice=A&maxPrice=B&page=N&sort=relevance|price|rating
GET  /v1/autocomplete?prefix=X           → string[]
```

### Recommendation Service

```
GET  /v1/recommendations?userId=X&context=homepage|pdp|cart&productId=Y → ProductId[]
```

---

## Step 3: Napkin Math — Recap

Already calculated above. Key numbers to mention in interview:
- ~57K peak read QPS → needs caching + read replicas
- ~290 peak orders/sec → manageable for RDBMS with connection pooling
- 100 TB image storage → S3 + CloudFront CDN
- Active inventory records: ~10M SKUs * 100 bytes = ~1 GB — fits in Redis

---

## Step 4: Core System Design (RANCS — C)

### High-Level Architecture

```
                         ┌─────────────────────────────────────────┐
                         │             Global Load Balancer         │
                         │        (AWS Global Accelerator / AnyCast)│
                         └────────────┬───────────┬────────────────┘
                                      │           │
               ┌──────────────────────▼─┐    ┌───▼──────────────────────┐
               │     API Gateway        │    │     API Gateway           │
               │     (NA Region)        │    │     (EU / APAC Region)    │
               └──────────┬─────────────┘    └──────────────────────────┘
                          │
          ┌───────────────┼────────────────────────────┐
          │               │                            │
    ┌─────▼─────┐   ┌─────▼────┐   ┌──────────┐  ┌───▼──────────┐
    │  Catalog  │   │  Order   │   │ Inventory │  │  Payment     │
    │  Service  │   │  Service │   │  Service  │  │  Service     │
    └─────┬─────┘   └─────┬────┘   └────┬──────┘  └───┬──────────┘
          │               │             │              │
    ┌─────▼──────┐  ┌─────▼──────┐ ┌───▼─────┐  ┌───▼──────────┐
    │ Aurora     │  │ Aurora     │ │ Redis   │  │ Payment      │
    │ Read       │  │ PostgreSQL │ │ Cluster │  │ Processor    │
    │ Replicas   │  │ (Primary)  │ │ (Inven.)│  │ (Stripe/etc) │
    └─────┬──────┘  └─────┬──────┘ └────┬────┘  └──────────────┘
          │               │             │
    ┌─────▼──────┐         │       ┌────▼────────────┐
    │ Elasticsearch│        │       │ Aurora          │
    │ (Search)    │   ┌─────▼────┐  │ (Inventory DB,  │
    └─────────────┘   │  Kafka   │  │  Source of Truth)│
                      │ (Events) │  └─────────────────┘
                      └──────────┘
                           │
               ┌───────────┼──────────────┐
               │           │              │
        ┌──────▼──┐  ┌──────▼──┐  ┌──────▼──────┐
        │ Recom.  │  │  Email/ │  │  Analytics  │
        │ Engine  │  │  Push   │  │  (Flink +   │
        │ (ML)    │  │  Notify │  │   Druid)    │
        └─────────┘  └─────────┘  └─────────────┘
```

### Data Models

#### Product Table (Aurora PostgreSQL — Catalog Primary)
```sql
CREATE TABLE products (
    product_id    UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    seller_id     UUID NOT NULL,
    title         TEXT NOT NULL,
    description   TEXT,
    category_path TEXT[],          -- e.g., {'Electronics', 'Phones', 'Smartphones'}
    price_cents   BIGINT NOT NULL,
    currency      CHAR(3) DEFAULT 'USD',
    images        JSONB,           -- [{url, alt, isPrimary}]
    attributes    JSONB,           -- {color, size, brand, ...}
    status        TEXT DEFAULT 'active' CHECK (status IN ('active','inactive','deleted')),
    created_at    TIMESTAMPTZ DEFAULT NOW(),
    updated_at    TIMESTAMPTZ DEFAULT NOW()
);
CREATE INDEX products_category ON products USING GIN(category_path);
CREATE INDEX products_seller   ON products(seller_id);
```

#### Inventory Table (Aurora PostgreSQL — Inventory DB)
```sql
CREATE TABLE inventory (
    product_id   UUID PRIMARY KEY,
    available    INT NOT NULL DEFAULT 0 CHECK (available >= 0),
    reserved     INT NOT NULL DEFAULT 0 CHECK (reserved >= 0),
    version      BIGINT NOT NULL DEFAULT 0,  -- optimistic locking
    updated_at   TIMESTAMPTZ DEFAULT NOW()
);
-- Reserve: UPDATE inventory SET reserved=reserved+1, available=available-1, version=version+1
--          WHERE product_id=$1 AND available>0 AND version=$2
```

#### Order Table (Aurora PostgreSQL — Orders DB)
```sql
CREATE TABLE orders (
    order_id        UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id         UUID NOT NULL,
    status          TEXT NOT NULL DEFAULT 'pending',
    total_cents     BIGINT NOT NULL,
    currency        CHAR(3) DEFAULT 'USD',
    shipping_addr   JSONB NOT NULL,
    idempotency_key TEXT UNIQUE NOT NULL,  -- prevents duplicate orders
    created_at      TIMESTAMPTZ DEFAULT NOW(),
    updated_at      TIMESTAMPTZ DEFAULT NOW()
);

CREATE TABLE order_items (
    item_id     UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    order_id    UUID REFERENCES orders(order_id),
    product_id  UUID NOT NULL,
    quantity    INT NOT NULL CHECK (quantity > 0),
    unit_price  BIGINT NOT NULL,
    snapshot    JSONB    -- product title/image at time of order (immutable)
);
```

### Read Path (Catalog Browsing)

```
User → CDN (cache miss) → API Gateway → Catalog Service
                                             ↓
                                     Redis (L1 cache, TTL 5min)
                                         hit → return
                                         miss → Aurora Read Replica
                                                 → populate Redis → return
```

Cache-aside pattern. Key: `product:{productId}`. Invalidation: on update, delete key from Redis and publish `product.updated` event to refresh Search Service.

### Write Path (Place Order)

```
User → API Gateway → Order Service
                         ↓
              1. Validate cart + check inventory (Redis snapshot)
              2. POST /inventory/reserve (Inventory Service)
                   → UPDATE inventory (optimistic lock, version check)
                   → If success: reservation token returned
                   → If fail (unavailable or version conflict): 409 → user sees "sold out"
              3. Create order record (status=pending) in Orders DB
              4. Initiate payment (Payment Service → Stripe)
                   → Payment webhook (async): success → order=confirmed, inventory.confirm()
                                              failure → order=failed, inventory.release()
              5. Publish OrderPlaced event to Kafka
                   → Notification Service (email/push)
                   → Analytics Service
                   → Recommendation Service (update user behavior)
```

### Inventory Reservation — Preventing Overselling

Key challenge: if 100 users simultaneously try to buy the last unit:

1. **Optimistic locking** on inventory table: version check in UPDATE prevents two concurrent updates from both succeeding.
2. **Redis reservation cache**: pre-cache available count. Quick read before hitting DB. Sync Redis from DB on every write.
3. **Reservation timeout**: held reservations expire in 15 minutes (cron or Redis TTL on reservation record). Released back to available pool.
4. **Saga compensation**: if payment fails, inventory.release() is called.

---

## Step 5: Multi-Region Replication Strategy

### Active-Active vs Active-Passive

| Aspect | Active-Active | Active-Passive |
|--------|--------------|----------------|
| Read latency | Lowest (serve from local region) | Higher (reads from primary region) |
| Write conflict risk | Yes (need conflict resolution) | No |
| RTO | Near-zero | Minutes (failover time) |
| Complexity | High | Medium |
| Cost | High (full capacity in each region) | Lower |

**Recommendation for this system:** 

- **Catalog, Search, Recommendations:** Active-Active. Eventual consistency. Reads served locally.
- **Orders, Payments, Inventory:** Active-Passive with fast failover. Strong consistency required. Primary region handles writes; secondary is hot standby.

### Replication Approach

```
NA Region (Primary)                    EU Region (Secondary)
┌────────────────────┐                ┌────────────────────┐
│  Aurora Primary    │──(replication)→│  Aurora Replica    │
│  (Orders, Inv)     │                │  (Orders, Inv)     │
│                    │                │  (promoted on fail) │
│  Kafka Primary     │──(MirrorMaker2)→│ Kafka Mirror       │
│  Elasticsearch     │──(CCR)────────→│  ES Cross-Cluster  │
└────────────────────┘                └────────────────────┘
```

### Global DNS Routing

- AWS Route 53 latency-based routing: users directed to nearest healthy region.
- Health checks: if NA region unhealthy, traffic shifts to EU within 60s.
- For writes (orders/payments): always route to primary region for strong consistency.
- GDPR: EU users' data must stay in EU region → user routing must be deterministic by geography for PII.

---

## Step 6: Search Architecture

### Elasticsearch Cluster Design

- **Index sharding:** Shard products by category prefix (to allow partition per category for hot categories).
- **Replication:** 1 primary + 2 replicas per shard (3x replication, HA).
- **Indexing pipeline:**
  ```
  Product update → Kafka topic → Search Indexer Consumer → Elasticsearch bulk index
  ```
  Async, eventually consistent. Typical lag: < 5 seconds.

- **Faceted search:** Elasticsearch aggregations for price ranges, ratings, categories.
- **Autocomplete:** Edge n-gram analyzer on product titles. Separate lightweight index.
- **Ranking:** BM25 base score + boosting by: sales velocity, review count, sponsored flag.

---

## Step 7: Recommendations Architecture

### Collaborative Filtering (Real-time + Batch)

```
User behavior events (clicks, purchases, dwell time)
           ↓ Kafka
    Real-time features: Redis sorted set per user (recently viewed last 20 items)
           ↓
    Batch pipeline (daily): ALS matrix factorization on purchase co-occurrence matrix
                            → item embedding vectors stored in Redis/Faiss
           ↓
    Recommendation API: ANN lookup (approximate nearest neighbor in embedding space)
                        + business rules filter (exclude out-of-stock, adult content)
                        + diversity injection (avoid all same brand)
```

### Cold Start (New User)

- No purchase history → use session behavior (items viewed in session) + popular items in browsed category.
- Progressive: after 3 interactions, switch to hybrid model.

---

## Step 8: CDN Architecture

- **Images:** Uploaded to S3 → CloudFront distribution → edge cached. Image variants (thumbnail, PDP, zoom) generated by Lambda@Edge on first request, then cached.
- **Static assets:** JS/CSS bundles versioned with content hash in filename → `Cache-Control: max-age=31536000, immutable`.
- **HTML pages:** SSR with ISR (Incremental Static Regeneration, Next.js pattern) or client-side rendering with API calls. Product pages: edge-cached for 60 seconds (low TTL for price updates).
- **Cache purge:** On price change or product update → CloudFront invalidation API (targeted by productId prefix).

---

## Step 9: Scale & Hardening (RANCS — S)

### Bottlenecks and Mitigations

| Component | Bottleneck | Mitigation |
|-----------|-----------|-----------|
| Catalog reads | High QPS | Redis + read replicas + CDN |
| Inventory writes | Contention on hot SKUs | Optimistic locking + Redis buffer |
| Order creation | DB write throughput | Connection pooling (PgBouncer), Aurora |
| Payment processing | External API latency | Async webhook, timeout + retry |
| Search indexing | Lag on bulk updates | Kafka consumer with bulk indexing |
| Recommendations | Cold start, stale vectors | Hybrid real-time + batch; ANN index |

### Failure Scenarios

1. **Inventory DB down:** Redis has last-known counts → allow reads, queue writes → eventual sync. Risk: oversell by margin. Acceptable for most SKUs; hard limit for "1 left."
2. **Payment gateway down:** Store payment intent + retry with exponential backoff. Order stays in `pending` state. User notified via email.
3. **Search cluster down:** Fallback to direct catalog DB queries (no ranking, basic filters). Degraded experience, not outage.
4. **Region failure:** Aurora read replica promoted to primary (5-10 min RTO with Aurora Global). Route 53 shifts traffic. APAC active-active handles its own reads.

### SPOF Analysis

- **API Gateway:** Multi-AZ, health-checked by load balancer.
- **Kafka:** Replication factor 3, min in-sync replicas = 2.
- **Redis:** Redis Cluster with 3 primary + 3 replica shards. Redis Sentinel for HA.
- **Aurora:** Multi-AZ by default. Aurora Global for cross-region.

---

## Step 10: Trade-off Summary

| Decision | Choice | Trade-off Accepted |
|----------|--------|--------------------|
| Inventory consistency | Strong (optimistic lock) | Higher write latency vs. eventual (oversell risk) |
| Catalog consistency | Eventual (Redis cache) | Stale price for ≤5 min during updates |
| Multi-region writes | Active-Passive | Higher write latency for EU/APAC → orders route to NA |
| Search consistency | Eventual (Kafka lag) | Index updates delayed up to 5s after product change |
| Payment sync | Async webhook | Order confirmed asynchronously; UI shows "processing" |
| Recommendations | Collaborative + session | Cold start problem; daily batch may lag real-time interests |

---

## Interview Self-Assessment

After your 60-minute attempt, score yourself:

- [ ] Did you clarify 5+ functional requirements and 4+ NFRs?
- [ ] Did you complete napkin math (QPS, storage, bandwidth)?
- [ ] Did you design all major services (catalog, inventory, order, payment, search, recommendations)?
- [ ] Did you explain the inventory reservation mechanism in detail?
- [ ] Did you address the multi-region strategy?
- [ ] Did you discuss CDN design?
- [ ] Did you identify at least 3 bottlenecks and mitigations?
- [ ] Did you discuss at least 2 failure scenarios?
- [ ] Did you articulate trade-offs explicitly?
- [ ] Did you stay on time?

**Score: /10 — Target: 8+ for Staff Engineer level**

---

*Next: [Day 58 — Real-Time Analytics Platform](./day-58.md)*
