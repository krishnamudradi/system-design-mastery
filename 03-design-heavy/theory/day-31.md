# Day 31 — Data Pipelines: Batch & Stream Processing

## Key Concepts

### Batch vs Stream Processing

| Aspect | Batch | Stream |
|--------|-------|--------|
| **Latency** | Minutes to hours | Milliseconds to seconds |
| **Throughput** | Very high | High |
| **Complexity** | Lower | Higher |
| **Use case** | Reports, ETL, ML training | Real-time fraud, alerts, feeds |
| **Tools** | Spark, Hadoop, dbt | Kafka Streams, Flink, Spark Streaming |

### Lambda Architecture (Batch + Speed Layer)

```
[Data Sources] → [Kafka] ──────────────────→ [Speed Layer (Flink)] → [Serving Layer]
                      ↓                                                     ↑
                [Batch Layer (Spark)] → [Batch Views] ──────────────────────┘
```

**Batch layer:** Accurate but high latency (hours). Recomputes everything from raw data.
**Speed layer:** Real-time but approximate. Only processes recent data.
**Serving layer:** Merges batch + real-time views.

**Kappa Architecture** (simplification): Use only streaming layer (Kafka + Flink). Reprocess from Kafka log when needed. Eliminates dual-system complexity.

### Apache Kafka as Data Pipeline

```
Source systems → Kafka Connect (source connectors) → Kafka Topics
Kafka Topics  → Kafka Connect (sink connectors) → Target systems
Kafka Topics  → Kafka Streams / Flink → Processed topics → Target
```

**Kafka Connect connectors:** JDBC, Debezium (CDC), S3, Elasticsearch, MongoDB

### Apache Flink (Stream Processing)

**Key concepts:**
- **Event time vs processing time**: Use event time for correct windowing
- **Watermarks**: Advance event time clock, handle late arrivals
- **Windows**: Tumbling (fixed), Sliding (overlapping), Session (gap-based)
- **State**: Keyed state per partition, checkpointed to durable storage

```
Flink job: count orders per user per 5-minute window
  Source: Kafka "orders" topic
  KeyBy: userId
  Window: TumblingEventTimeWindows(5 minutes)
  Aggregate: count
  Sink: Kafka "order-counts" topic / Redis / Elasticsearch
```

### Change Data Capture (CDC)
Capture database changes in real-time without polling.

```
PostgreSQL WAL → Debezium → Kafka → Stream processors / Data warehouse
```

**Uses:** Real-time sync to search index, cache invalidation, audit log, replication.

## Trade-offs

| Decision | Pros | Cons |
|----------|------|------|
| Batch only | Simple, complete | High latency |
| Stream only (Kappa) | Real-time, simple architecture | Reprocessing complex |
| Lambda arch | Best of both | Two systems to maintain |
| Event time | Correct results | Watermark tuning needed |
| Processing time | Simpler | Incorrect for late events |

## FAANG Interview Tips

- Distinguish between event time (when it happened) and processing time (when we saw it)
- Mention exactly-once processing: Kafka + Flink provide this with idempotent sinks
- CDC is the answer to "how do you sync database changes to Elasticsearch in real-time"
- Kappa architecture is preferred for new systems (Kafka Streams or Flink alone)

## Practice Questions

1. What is the difference between event time and processing time in stream processing?
2. Design a real-time fraud detection pipeline for credit card transactions.
3. How does CDC differ from polling for change detection?
4. Explain the Lambda architecture. What problem does it solve?
5. Design a data pipeline that computes user engagement metrics in real-time for 10M users.
