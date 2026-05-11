# RANCS Framework — Step-by-Step Guide

> A 45-minute structured approach to system design interviews

## Overview

```
R — Requirements    (3–5 min)
A — API Design      (2–3 min)
N — Napkin Math     (3–5 min)
C — Core Design    (10–15 min)
S — Scale & Harden  (5–8 min)
```

---

## R — Requirements (3–5 minutes)

### Goal
Demonstrate that you don't jump into solutions. Force the interviewer to be your product manager.

### Checklist
- [ ] Ask: "Can I take a few minutes to clarify requirements?"
- [ ] Identify 3–5 **functional requirements** (what the system does)
- [ ] List 3–4 **out-of-scope** items (what you're NOT building)
- [ ] Identify NFRs: availability, latency, consistency, scale
- [ ] Ask about **scale**: DAU, QPS order of magnitude
- [ ] Confirm **user types**: read-heavy? write-heavy? global?

### Example Questions
- "Is this read-heavy or write-heavy?"
- "Do we need real-time updates or is polling acceptable?"
- "What availability SLA are we targeting?"
- "Are we designing for a specific geographic region or globally?"
- "How many daily active users are we expecting at launch and in 2 years?"

### Red Flag to Avoid
Starting to draw architecture before this phase ends. Always close with: *"OK, so to summarize: our system needs to do X, Y, Z, with ~N QPS and P99 < X ms. Does that match your expectations?"*

---

## A — API Design (2–3 minutes)

### Goal
Define the contract before implementation. Shows product-level thinking.

### Checklist
- [ ] Define REST endpoints (or gRPC methods) for core operations
- [ ] Include request parameters and response shape
- [ ] Consider pagination for list endpoints
- [ ] Mention auth header if required
- [ ] Keep it concise — 3–5 endpoints, not 20

### Format
```
POST   /v1/resource          → Create
GET    /v1/resource/{id}     → Read
GET    /v1/resource?params   → List with pagination
PUT    /v1/resource/{id}     → Update
DELETE /v1/resource/{id}     → Delete
```

### Example (URL Shortener)
```
POST /v1/urls
  Body: { longUrl, customAlias?, expiresAt? }
  Response: { shortCode, shortUrl, expiresAt }

GET /v1/urls/{shortCode}  → 301 redirect

GET /v1/urls/{shortCode}/analytics
  Response: { clicks, uniqueVisitors, topCountries, clicksOverTime }
```

---

## N — Napkin Math (3–5 minutes)

### Goal
Show quantitative thinking. Validate your architecture choices with numbers.

### Checklist
- [ ] State DAU assumption (ask if not given)
- [ ] Calculate Read QPS = DAU × reads/user / 86,400
- [ ] Calculate Write QPS = DAU × writes/user / 86,400
- [ ] Calculate Peak QPS = QPS × 3
- [ ] Estimate storage per record
- [ ] Calculate total storage (with retention period)
- [ ] Estimate bandwidth
- [ ] State design implication: *"At 12K QPS, a single DB won't cut it — we need sharding"*

### Template
```
DAU: [X million]
Reads/user/day: [X]
Read QPS: X × X / 86,400 ≈ [X] (peak: [X×3])
Write QPS: [X]
Record size: [X KB]
Storage/day: Write_QPS × record_size × 86,400 ≈ [X GB]
Total (5 yr): [X TB/PB]
Bandwidth: Peak_QPS × avg_response_size ≈ [X MB/s]
Cache: 20% of hot data = [X GB]
```

---

## C — Core Design (10–15 minutes)

### Goal
Draw a high-level architecture and deep-dive into 1–2 critical components.

### Checklist
- [ ] Draw ASCII or whiteboard diagram with labeled components
- [ ] Explain the **write path**: client → load balancer → service → DB
- [ ] Explain the **read path**: separate from write if CQRS
- [ ] Define the **data model** (key tables, columns, types, indexes)
- [ ] Justify each major **technology choice** with a reason
- [ ] Mention at least one **interesting design decision**

### Architecture Template
```
[Client] → [CDN] → [Load Balancer]
                        ↓
              [API Gateway / Auth]
                        ↓
              [Service Layer]
              /          \
    [Cache (Redis)]   [Primary DB]
                           ↓
                    [Read Replicas]
                           ↓
                    [Message Queue]
                           ↓
                    [Worker Services]
                           ↓
                    [Object Storage]
```

### Data Model Tips
- Name your tables: `urls`, `users`, `events`
- Include primary key, foreign keys, indexed columns
- Mention partition key if using NoSQL
- Show the schema for the hot path — don't try to model everything

---

## S — Scale & Harden (5–8 minutes)

### Goal
Demonstrate Staff-level thinking: what breaks at scale, how you defend against it.

### Checklist
- [ ] Identify 2–3 **bottlenecks** in your design
- [ ] Identify **Single Points of Failure** (SPOFs)
- [ ] Walk through **failure scenarios** (what happens if X goes down?)
- [ ] Discuss **horizontal scaling** strategy for each bottleneck
- [ ] Present at least 2 **trade-offs** you made
- [ ] Mention **monitoring** and observability

### Bottleneck Patterns
| Bottleneck | Solution |
|------------|----------|
| DB write throughput | Sharding, CQRS, async writes |
| DB read throughput | Read replicas, caching |
| Single service | Horizontal scaling, stateless |
| Cache stampede | Probabilistic early expiry, locks |
| Hot partitions | Better partition key, consistent hashing |
| Network bandwidth | CDN, compression, pagination |

### Trade-off Table Template
| Decision | Chose | Gave Up | Reason |
|----------|-------|---------|--------|
| Async writes | Throughput | Durability | Writes are idempotent |
| Eventually consistent reads | Availability | Strong consistency | Read-heavy, stale ok |
| Cassandra over MySQL | Write scale | JOIN support | Time-series data |

---

## Full Interview Script Template

```
"Let me start by understanding the requirements..."
[R phase — 3-5 min]

"Now let me sketch the API contract..."
[A phase — 2-3 min]

"Before jumping into architecture, let me do some napkin math..."
[N phase — 3-5 min]

"OK, here's my proposed high-level design..."
[C phase — 10-15 min]

"Let me now stress-test this design..."
[S phase — 5-8 min]

"In summary, the key trade-offs I made were X and Y.
 The most interesting design decision was Z.
 I'm happy to deep-dive into any component."
```
