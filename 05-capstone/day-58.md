# Day 58 — Capstone Design Challenge 2: Real-Time Analytics Platform (Mixpanel / Amplitude Style)

> **Challenge type:** Full-system design  
> **Difficulty:** Staff/Principal Engineer level  
> **Time allowed:** 60 minutes (self-timed)  
> **Prerequisite modules:** 01 Foundations, 02 Building Blocks, 03 Design Heavy

---

## Problem Statement

Design a real-time analytics platform like Mixpanel or Amplitude. The system ingests behavioral events from web/mobile clients, processes them in real time, and serves interactive OLAP queries including funnels, cohorts, retention, and dashboards. Scale: 10 billion events per day, 50,000 SaaS tenants, sub-second dashboard query latency for recent data.

---

## Step 1: Requirements Clarification (RANCS — R)

### Functional Requirements

- **Event Ingestion:** Accept events from any client (web, iOS, Android, server-side SDKs).
- **Funnel Analysis:** Given a sequence of event types, show conversion rates at each step.
- **Cohort Analysis:** Group users by shared characteristic (e.g., signed up in January) and track behavior over time.
- **Retention Analysis:** Week-over-week or day-over-day retention curves.
- **Dashboard:** Real-time and historical charts. Metrics: event counts, unique users, percentiles.
- **Segmentation:** Filter any query by user properties or event properties.
- **Data Retention Tiers:** Hot data (recent 90 days) for fast queries; warm data (90d–2yr); cold archive.

### Non-Functional Requirements

| NFR | Target |
|-----|--------|
| Ingestion throughput | 10B events/day → ~115,000 events/sec (peak 3x = 350K/sec) |
| Ingestion latency | < 200ms end-to-end (event visible in dashboards) |
| Query latency (dashboard) | P99 < 2s for last-7-day queries |
| Query latency (ad-hoc) | P99 < 30s for 90-day range, complex funnel |
| Availability | 99.9% ingestion, 99.5% query |
| Multi-tenancy | 50K tenants, complete data isolation |
| Scalability | Horizontal at every tier |
| Data durability | At-least-once delivery; deduplication in processing |

### Scale Estimates (Napkin Math)

```
Events/day:   10 billion
Events/sec:   10B / 86,400 = ~115,000 eps (avg)
Peak eps:     115,000 * 3 = ~350,000 eps

Avg event size: 500 bytes (JSON with properties)
Raw ingestion bandwidth: 350,000 * 500 B = 175 MB/s raw, ~1.5 TB/day compressed

Storage per day (compressed 10:1): 1.5 TB / 10 = ~150 GB/day
Storage for 90 days (hot):         150 GB * 90 = ~13.5 TB
Storage for 2 years (warm):        150 GB * 730 = ~110 TB
Storage total (cold archive):      10 years = ~550 TB → S3 Glacier

Kafka partitions needed:
  350,000 eps * 500 B = 175 MB/s throughput
  Kafka partition throughput: ~10 MB/s
  Minimum partitions: 175 / 10 = ~18 partitions (use 64 for headroom)

OLAP query nodes:
  50K tenants, avg 5 concurrent queries each during business hours
  = 250K concurrent queries is unrealistic; realistic: 5K concurrent across tenants
  Apache Druid: each historical node handles ~200 concurrent queries
  → ~25 historical nodes for P99 query latency targets
```

---

## Step 2: API Design (RANCS — A)

### Event Ingestion API

```
POST /v1/events
Content-Type: application/json
Authorization: Bearer {projectApiKey}

{
  "events": [
    {
      "event":       "Button Clicked",
      "distinctId":  "user_12345",
      "timestamp":   "2026-01-15T10:23:45.123Z",
      "properties":  {
        "button_name": "Sign Up",
        "page":        "/home",
        "$os":         "iOS",
        "$browser":    "Safari"
      }
    }
  ]
}

→ 200 OK { "status": "queued", "count": 1 }
```

Batch up to 1,000 events per request. SDK batches locally and flushes every 2 seconds or 100 events.

### Query API

```
POST /v1/queries/funnel
{
  "projectId": "proj_abc",
  "steps": [
    { "event": "Page Viewed", "filters": [{"prop": "page", "op": "=", "val": "/home"}] },
    { "event": "Button Clicked", "filters": [{"prop": "button_name", "op": "=", "val": "Sign Up"}] },
    { "event": "User Signed Up" }
  ],
  "dateRange": { "from": "2026-01-01", "to": "2026-01-31" },
  "conversionWindow": "7d",
  "breakdown": "properties.$os"
}
→ { "steps": [...], "conversionRates": [...], "breakdown": {...} }

POST /v1/queries/retention
{
  "projectId":  "proj_abc",
  "seedEvent":  "User Signed Up",
  "returnEvent": "Session Started",
  "unit":       "week",
  "cohortRange": { "from": "2026-01-01", "to": "2026-01-31" }
}

GET  /v1/queries/{queryId}        → async query status + result
POST /v1/queries/metric           → simple count/unique/percentile over time range
```

---

## Step 3: System Architecture

### Ingestion Layer

```
Client SDK (batch, retry, dedup)
        ↓
Load Balancer (L7, sticky per projectId optional)
        ↓
Ingestion Service (stateless, horizontally scaled)
   - Validate API key → Redis lookup (projectId → tenantId)
   - Validate event schema (required fields, max size 64 KB)
   - Enrich: add server_timestamp, geo from IP (MaxMind GeoIP)
   - Write to Kafka (partition key = tenantId, for per-tenant ordering)
        ↓
Kafka Cluster (64 partitions, RF=3, retention 7 days)
```

**Why Kafka?**
- Durable buffer: survives downstream processing failures.
- Replay: reprocess events if processing bug found.
- Consumer groups: multiple independent consumers (stream processor, archiver, real-time aggregator).
- Throughput: 10 MB/s per partition * 64 = 640 MB/s capacity — well above 175 MB/s requirement.

### Stream Processing Layer

```
Kafka
  ├── Consumer Group 1: Apache Flink (stream processor)
  │       - Deduplication: exactly-once via Flink checkpointing + event idempotency key
  │       - Sessionization: group events into sessions (30-min inactivity gap)
  │       - Real-time aggregates: tumbling window (1-min, 5-min) → Redis counters
  │       - Enrichment: join with user properties (from Redis lookup)
  │       - Write to: Apache Druid (real-time ingestion via Druid's Kafka indexing service)
  │
  └── Consumer Group 2: Archiver
          - Batch events into Parquet files (1-hour windows)
          - Write to S3 (partitioned by tenantId/date/hour)
          - Register in AWS Glue catalog for ad-hoc queries via Athena
```

**Deduplication strategy:**
- Client SDK generates a UUID per event (`messageId`).
- Flink maintains a deduplification state store (RocksDB state backend) with 24-hour window.
- Events with duplicate `messageId` within window are dropped.
- After 24h: assume SDK won't retry; state is evicted.

### OLAP Storage (Apache Druid)

Why Druid for this use case:
- Columnar storage with bitmap indexes → fast aggregations
- Real-time ingestion via Kafka indexing service (seconds to queryable)
- Pre-aggregated rollup: store event count/unique user sketches (HyperLogLog) at minute granularity
- Tiered storage: recent data in fast SSDs, older in deep storage (S3)

#### Druid Data Source Schema (Flat Denormalized)

```
Dimension columns (string, for filtering/grouping):
  tenant_id, project_id, event_name, distinct_id,
  properties.* (dynamic columns — up to 50 indexed props per project)

Metric columns (numeric, pre-aggregated):
  count (longSum), unique_users (HLLSketch)

Time column: __time (milliseconds)

Rollup granularity: 1 minute (raw events rolled up per minute-bucket per dimension)
```

**Cardinality challenge:** 50K tenants * potentially millions of distinct property values → use sparse column encoding and per-tenant data source (or multi-tenant data source with tenant_id as first dimension for efficient pruning).

### Query Layer

```
Client → Dashboard API → Query Planner
                              ↓
               ┌─────────────┴──────────────┐
               │                            │
         Druid Query                 Cache Layer
         (< 2 years)                 (Redis, 5-min TTL)
               │                    ↑ hit on identical query
         (Druid native SQL           │
          or JSON-over-HTTP API)     │
               │                    │
         Result → cache → return
               │
         For > 2 years:
         Athena (Presto) → S3 Parquet
         (slow: 30s-5min, background job, async result)
```

### Funnel Query Execution

Funnel analysis is the hardest query type:

```sql
-- Simplified: find users who did Step 1 then Step 2 within conversion window

WITH step1 AS (
    SELECT distinct_id, MIN(__time) AS step1_time
    FROM events
    WHERE tenant_id = 'T1' AND event_name = 'Page Viewed'
      AND __time BETWEEN :start AND :end
    GROUP BY distinct_id
),
step2 AS (
    SELECT e.distinct_id, MIN(e.__time) AS step2_time
    FROM events e
    JOIN step1 s ON e.distinct_id = s.distinct_id
    WHERE e.event_name = 'Button Clicked'
      AND e.__time BETWEEN s.step1_time AND s.step1_time + INTERVAL '7' DAY
    GROUP BY e.distinct_id
)
SELECT
    COUNT(DISTINCT s1.distinct_id) AS step1_count,
    COUNT(DISTINCT s2.distinct_id) AS step2_count,
    COUNT(DISTINCT s2.distinct_id) * 100.0 / COUNT(DISTINCT s1.distinct_id) AS conversion_rate
FROM step1 s1
LEFT JOIN step2 s2 ON s1.distinct_id = s2.distinct_id;
```

Druid optimization: pre-filter by tenant_id + time range first (massively reduces scan), then execute funnel join on reduced dataset.

### Cohort Analysis

Cohorts require joining two scans across potentially the full retention window:

1. **Cohort definition scan:** Find all users who did seed event in cohort window.
2. **Activity scan:** For each subsequent period, count how many cohort users were active.

Implementation: pre-compute cohorts daily as a batch job (Apache Spark on S3 data), store results in PostgreSQL for fast dashboard retrieval. Real-time cohort queries fall back to Druid with approximation (HLL for unique user counts).

---

## Step 4: Multi-Tenancy Design

### Data Isolation

- **Kafka:** Each tenant's events partitioned by `tenantId` (same partition → sequential processing, helpful for ordering guarantees within tenant).
- **Druid:** Option A — shared data source with `tenant_id` dimension + Druid datasource-level security (simpler, risk of noisy-neighbor). Option B — separate Druid datasource per tenant (full isolation, operational overhead at 50K scale). **Choose:** Shared data source for small/medium tenants; dedicated datasource for enterprise tier (large volume tenants).
- **S3 Archive:** `s3://analytics-archive/{tenantId}/{year}/{month}/{day}/{hour}/*.parquet` — natural isolation.
- **Query layer:** All queries server-side enforce `tenant_id = :currentTenantId` predicate. Cannot bypass via API.

### Rate Limiting per Tenant

- Ingestion: per-projectApiKey rate limit in Ingestion Service (Redis sliding window counter).
- Free tier: 1,000 events/sec max.
- Pro tier: 10,000 events/sec.
- Enterprise: negotiated.
- Kafka back-pressure: if consumer lag grows, ingestion service applies back-pressure (HTTP 429).

---

## Step 5: Data Retention Tiers

```
┌─────────────────────────────────────────────────────────────┐
│ Hot Tier (0–90 days)                                        │
│ Storage: Druid historical nodes (SSD-backed, in-cluster)    │
│ Query latency: < 2s                                         │
│ Format: Druid segments (columnar, compressed)               │
├─────────────────────────────────────────────────────────────┤
│ Warm Tier (90 days – 2 years)                               │
│ Storage: Druid deep storage (S3) + Druid historical nodes   │
│ Query latency: < 30s (cold segments loaded on demand)       │
│ Format: Druid segments on S3                                │
├─────────────────────────────────────────────────────────────┤
│ Cold Tier (2+ years)                                        │
│ Storage: S3 Glacier or S3 Intelligent-Tiering               │
│ Query: Athena (async, minutes-level latency)                │
│ Format: Parquet partitioned by tenant/date/hour             │
└─────────────────────────────────────────────────────────────┘
```

Retention policy enforcement: Druid retention rules auto-drop segments past 90 days from hot nodes. S3 lifecycle policies auto-transition to Glacier after 2 years. GDPR deletion: tag user's `distinct_id` for deletion; async deletion job removes from all tiers.

---

## Step 6: Dashboard Rendering

### Real-Time vs. Historical Blending

```
Dashboard request for metric "Daily Active Users, last 30 days"
     ↓
Query Planner splits into:
  [0–29d]: Druid query (fast, pre-aggregated)
  [30d]:   Cache check → Druid

Result: merge time series, render chart
```

### Caching Strategy

- **Query result cache:** Redis with key = hash(tenantId + query parameters + time window rounded to 5-min bucket). TTL: 5 min for recent data, 1 hour for > 7-day historical.
- **Dashboard-level cache:** Pre-warm commonly accessed dashboards on schedule (10-min intervals for active dashboards).
- **Materialized views:** For extremely common queries (e.g., DAU/WAU/MAU) — pre-compute hourly in Flink, store in Redis timeseries. Read directly without Druid query.

---

## Step 7: Scale & Hardening (RANCS — S)

### Bottlenecks

| Component | Bottleneck | Solution |
|-----------|-----------|---------|
| Ingestion throughput | 350K eps peak | Scale ingestion service pods horizontally; Kafka partitions absorb spikes |
| Kafka consumer lag | Slow Flink processing | Add Flink task manager nodes; tune parallelism |
| Druid query latency | High-cardinality scans | Druid data cube rollup; limit indexed dimensions |
| Funnel query complexity | Cross-join scans | Pre-compute frequent funnels; query result caching |
| Cold cohort queries | Full S3 scan | Batch pre-compute cohorts with Spark daily |
| Deduplication state | State store size | RocksDB incremental checkpointing; 24h TTL |

### Failure Scenarios

1. **Kafka cluster failure:** Ingestion service buffers events in local memory (bounded buffer, 10K events). Beyond buffer: 503 to client. SDK retries with backoff. Events replayed when Kafka recovers.
2. **Flink checkpoint failure:** Flink restores from last successful checkpoint (at-least-once delivery). Dedup state handles re-processed duplicates.
3. **Druid historical node failure:** Segments replicated across nodes (replication factor 2+). Queries re-routed automatically by Druid broker.
4. **Redis cache failure:** Fall through to Druid for all queries (2-3x higher load, within capacity headroom).

---

## Step 8: Trade-off Summary

| Decision | Choice | Trade-off |
|----------|--------|-----------|
| Event delivery semantics | At-least-once + dedup | Simpler than exactly-once; tiny memory for dedup state |
| OLAP engine | Apache Druid | Excellent time-series OLAP; complex ops; not great for joins |
| Funnel query | Runtime query on Druid | Flexible; slow for 90-day windows → cache or pre-compute |
| Cohort analysis | Batch pre-compute (Spark) | Results are 24h stale; real-time via Druid approximation |
| Multi-tenancy | Shared datasource + row-level security | Simpler ops; noisy neighbor risk → mitigate with rate limiting |
| Retention blending | Druid (hot) + Athena (cold) | Different query engines; API hides this complexity |

---

## Interview Self-Assessment Checklist

- [ ] Articulated ingestion pipeline end-to-end (SDK → Kafka → Flink → Druid)
- [ ] Calculated scale: 115K eps avg, 350K eps peak
- [ ] Justified Kafka for durable buffering + replay
- [ ] Explained deduplication approach (exactly-once semantics)
- [ ] Designed Druid schema with rollup and HLL sketch
- [ ] Described funnel query execution with SQL sketch
- [ ] Explained data retention tiers (hot/warm/cold)
- [ ] Addressed multi-tenancy data isolation
- [ ] Identified at least 3 bottlenecks and mitigations
- [ ] Articulated key trade-offs

**Score: /10 — Target: 8+ for Staff Engineer level**

---

*Next: [Day 59 — Global Identity & Auth Platform](./day-59.md)*
