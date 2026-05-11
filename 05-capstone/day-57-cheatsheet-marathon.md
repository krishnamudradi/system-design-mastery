# Day 57 — Cheatsheet Marathon: Master Revision

---

## Napkin Math Formulas

| Formula | Expression |
|---------|-----------|
| Write QPS | `(DAU × writes/day) / 86,400` |
| Read QPS | `(DAU × reads/day) / 86,400` |
| Storage / year | `writes/day × avg_size_bytes × 365` |
| Bandwidth (inbound) | `write QPS × avg_payload_bytes` |
| Bandwidth (outbound) | `read QPS × avg_response_bytes` |
| Cache memory | `read QPS × avg_obj_size × cache_TTL_sec` |
| Replication storage | `raw_storage × replication_factor` |
| Partition count | `total_throughput / throughput_per_partition` |

**Constants to memorise**
- Seconds/day: **86,400** (use 100K for rounding)
- 1 GB = 10^9 bytes · 1 TB = 10^12 · 1 PB = 10^15
- RAM read: 100 ns · SSD read: 100 µs · HDD seek: 10 ms · Network (same DC): 500 µs
- Typical Kafka partition: **1 MB/s** throughput

---

## Tech Selection Choices

| Need | Default Choice | When to Switch |
|------|---------------|----------------|
| Relational data + ACID | PostgreSQL | If >10 TB sharding needed → CockroachDB |
| Key-value cache | Redis | If >1 TB → Redis Cluster; if persistence-first → RocksDB |
| Document store | MongoDB | If schema is strict → use Postgres instead |
| Wide-column / time-series | Cassandra | If queries are complex → ClickHouse |
| Search / full-text | Elasticsearch | If simple prefix → Redis Trie or DB index |
| Message queue (throughput) | Kafka | If simple task queue → SQS/RabbitMQ |
| Object storage | S3 | Always; self-hosted → MinIO |
| CDN | CloudFront / Cloudflare | Irrelevant to choose brand; explain caching strategy |
| Real-time comms | WebSocket | If server-push only → SSE; if fire-and-forget → HTTP long poll |
| Geo-index | Redis GEOADD | If complex polygon queries → PostGIS |
| Distributed lock | Redis SETNX + TTL | If strong consistency needed → etcd / ZooKeeper |
| Service mesh | Envoy sidecar | If simple LB only → NGINX |

---

## Non-Functional Requirements (NFRs) Checklist

**Performance**
- [ ] p50 / p99 latency target defined
- [ ] Read QPS and Write QPS estimated
- [ ] Cache hit ratio target (usually ≥ 80%)

**Scalability**
- [ ] Horizontal scale path identified
- [ ] Shard key chosen; hotspot risk addressed
- [ ] Read replicas for read-heavy services

**Availability**
- [ ] SLA defined (99.9% = 8.7 hr/yr downtime; 99.99% = 52 min/yr)
- [ ] Multi-AZ or multi-region strategy
- [ ] Graceful degradation on dependency failure

**Consistency**
- [ ] CAP theorem position stated (CP or AP)
- [ ] Eventual vs strong consistency — justified per component
- [ ] Conflict resolution strategy (last-write-wins, CRDT, user-resolves)

**Durability**
- [ ] Replication factor (usually 3)
- [ ] Backup / point-in-time recovery
- [ ] Write-ahead log / append-only store for critical data

**Security**
- [ ] AuthN/AuthZ method stated
- [ ] Data encrypted at rest and in transit
- [ ] PII handling / GDPR considered

**Observability**
- [ ] Metrics: RED (Rate, Errors, Duration) per service
- [ ] Distributed tracing mentioned
- [ ] Alerting on SLO breach

---

## Top 10 Rejection Reasons

| # | Reason | Fix |
|---|--------|-----|
| 1 | Skipped requirements clarification | Always spend 5 min asking questions first |
| 2 | No capacity estimates | Calculate QPS + storage before architecture |
| 3 | Monolith with no scale plan | Name horizontal scale strategy per component |
| 4 | Wrong database for the use case | Apply tech selection matrix above |
| 5 | No trade-off articulation | Always compare ≥2 options with pros/cons |
| 6 | Forgot consistency / CAP | State your position explicitly for each data store |
| 7 | No deep dive on the hardest component | Pick the trickiest part and go deep unprompted |
| 8 | Over-engineered for stated scale | Match complexity to the numbers you estimated |
| 9 | Didn't handle failure cases | Ask yourself: what happens if X crashes? |
| 10 | Poor communication / jumped around | Narrate your diagram top-down, left-to-right |

---

## RANCS Steps (Quick Reference)

| Step | Time Budget | Key Output |
|------|------------|-----------|
| **R** — Requirements | 5 min | Functional list (5–8 items) + NFRs (latency, scale, SLA) |
| **A** — Architecture | 10 min | High-level box diagram, all major services named |
| **N** — Napkin Math | 5 min | Write QPS, Read QPS, Storage/year, Bandwidth |
| **C** — Core Components | 15 min | Deep dive on 1–2 critical components with schema/algo |
| **S** — Scale | 10 min | Sharding strategy, replication, caching, bottleneck mitigation |

**Total: 45 min** — Leave 5 min buffer for interviewer questions.
