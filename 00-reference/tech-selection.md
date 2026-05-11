# Technology Selection Guide

> Don't memorize tools. Memorize the *why* behind each choice.

## Databases

### Relational (SQL)

| Database | Use When | Avoid When |
|----------|----------|------------|
| **PostgreSQL** | ACID transactions, complex queries, JSONB flexibility, geospatial | Massive write throughput (>50K QPS) |
| **MySQL** | High-read workloads, wide ecosystem, simple schemas | Complex analytics, advanced JSON |
| **SQLite** | Embedded, test fixtures, single-file | Any multi-process or distributed use |

**When to choose PostgreSQL:** *"We need ACID guarantees for payment records and our access pattern includes complex JOINs. PostgreSQL's MVCC minimizes lock contention and JSONB handles our flexible metadata."*

### NoSQL — Document

| Database | Use When | Avoid When |
|----------|----------|------------|
| **MongoDB** | Flexible schema, document-centric, horizontal scale | Strong consistency, complex joins |
| **CouchDB** | Offline-first, conflict resolution built-in | High write throughput |

### NoSQL — Wide Column

| Database | Use When | Avoid When |
|----------|----------|------------|
| **Cassandra** | High write throughput, time-series, partition by ID/time | Complex queries, strong consistency |
| **HBase** | Hadoop ecosystem, very large tables | Operational simplicity |

**When to choose Cassandra:** *"We're writing millions of IoT sensor readings per second, partitioned by deviceId+timestamp. Cassandra's LSM tree gives us write-optimized throughput and we don't need JOINs."*

### NoSQL — Key-Value

| Database | Use When | Avoid When |
|----------|----------|------------|
| **Redis** | Cache, session store, leaderboards, pub/sub, rate limiting | Durable primary storage (unless RDB/AOF configured) |
| **DynamoDB** | Serverless, AWS-native, predictable performance | Complex queries, cost at high throughput |
| **etcd** | Configuration, distributed locks, service discovery | General-purpose storage |

### Search

| Database | Use When | Avoid When |
|----------|----------|------------|
| **Elasticsearch** | Full-text search, log aggregation, analytics, facets | Primary transactional store |
| **OpenSearch** | Same as Elasticsearch, open-source fork | |
| **Typesense** | Simpler search, lower ops overhead | Complex aggregations |

### Time-Series

| Database | Use When | Avoid When |
|----------|----------|------------|
| **InfluxDB** | Metrics, monitoring, IoT telemetry | General-purpose data |
| **TimescaleDB** | Time-series on PostgreSQL, SQL familiarity | Very high cardinality |
| **Prometheus** | Scrape-based metrics, Kubernetes native | Long-term storage (use Thanos) |

### Graph

| Database | Use When | Avoid When |
|----------|----------|------------|
| **Neo4j** | Social networks, recommendation engines, fraud detection | Simple relational data |

---

## Caching

| Technology | Use When | Notes |
|------------|----------|-------|
| **Redis** | Shared cache, sessions, distributed locks, pub/sub | Rich data structures: sorted sets, bitmaps |
| **Memcached** | Simple KV cache, multi-threaded, high connection count | Simpler than Redis, less features |
| **CDN (CloudFront, Akamai)** | Global static assets, HTML/JS/CSS, large media | Edge caching, reduces origin load |
| **In-process cache** | Hot config, feature flags, same-host data | No network, but not shared |

---

## Messaging & Streaming

| Technology | Use When | Notes |
|------------|----------|-------|
| **Apache Kafka** | Event streaming, durable log, replay, fan-out | Consumer groups, high throughput, partitioned |
| **RabbitMQ** | Task queues, DLQ, priority queues, routing | Push model, good for work distribution |
| **AWS SQS** | Managed queue, serverless, simple at-least-once | No replay, simpler than Kafka |
| **AWS SNS** | Fan-out pub/sub, multi-subscriber notifications | Pairs with SQS |
| **Redis Pub/Sub** | Simple in-memory pub/sub, non-durable | Fast, but no persistence |

**Kafka vs RabbitMQ:**
- Kafka: you need **replay** or **stream processing** or **high throughput** → Kafka
- RabbitMQ: you need **task queues** with **priority** and **DLQ** → RabbitMQ

---

## Communication Protocols

| Protocol | Use When | Avoid When |
|----------|----------|------------|
| **REST (HTTP/1.1)** | Public APIs, browser clients, simple CRUD | Streaming, low latency |
| **gRPC (HTTP/2)** | Internal microservices, strong typing, streaming | Browser clients (without grpc-web) |
| **GraphQL** | Complex data fetching, mobile clients, BFF | Simple CRUD, high volume writes |
| **WebSockets** | Real-time bidirectional (chat, gaming, live updates) | Stateless services without sticky sessions |
| **Server-Sent Events** | Real-time server→client (notifications, feeds) | Bidirectional communication |
| **Long Polling** | Simple real-time with HTTP fallback | Low latency requirements |

---

## Storage

| Technology | Use When | Notes |
|------------|----------|-------|
| **S3 / Azure Blob** | Object storage: images, video, backups | Cheap, durable, CDN-ready |
| **HDFS** | Big data processing, Hadoop ecosystem | High throughput, batch-oriented |
| **NFS / EFS** | Shared file system across instances | Higher latency than S3 |

---

## Compute / Orchestration

| Technology | Use When | Notes |
|------------|----------|-------|
| **Kubernetes** | Container orchestration at scale | Auto-scaling, service mesh, self-healing |
| **AWS Lambda** | Event-driven, short functions, variable load | Cold starts, 15-min limit |
| **ECS / Fargate** | Container workloads without K8s overhead | AWS-native, simpler |

---

## Interview Tip

When choosing a technology, always use this format:

*"I'm choosing [Technology] because [specific reason tied to our NFRs and access pattern]. The trade-off is [what we give up], which is acceptable because [justification]."*

Never say: *"I'll use Kafka because it's popular."*
