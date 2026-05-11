# Message Queues Cheatsheet

## Kafka vs RabbitMQ vs SQS vs Redis Streams

| Feature | Kafka | RabbitMQ | AWS SQS | Redis Streams |
|---------|-------|----------|---------|---------------|
| **Model** | Log-based pub/sub | Message broker (push) | Managed queue (pull) | Append-only log |
| **Throughput** | Millions msg/sec | ~50K msg/sec | ~3K msg/sec (standard) | ~100K msg/sec |
| **Retention** | Time/size-based (default 7d) | Until consumed (or TTL) | Up to 14 days | Memory-bound (trim by count or age) |
| **Replay** | Yes (seek by offset) | No (once acked, gone) | No | Yes (read from any ID) |
| **Consumer model** | Pull (consumer group) | Push (subscriptions) | Pull (long poll) | Pull (XREAD / XREADGROUP) |
| **Ordering** | Per-partition guarantee | Per-queue (single consumer) | No (Standard); Yes (FIFO) | Per-stream |
| **Delivery** | At-least-once (exactly-once via transactions) | At-least-once | At-least-once (Standard); exactly-once (FIFO) | At-least-once |
| **Ops complexity** | High (ZooKeeper/KRaft, brokers) | Medium (Erlang runtime) | None (managed) | Low (part of Redis) |
| **Best for** | Event streaming, audit log, analytics | Task queues, routing, RPC | Simple decoupling, serverless | Lightweight streams, activity feeds |
| **Managed offering** | Confluent Cloud, MSK | CloudAMQP, AmazonMQ | SQS (native) | Upstash, Redis Cloud |

## Key Terms

| Term | Definition |
|------|-----------|
| **Partition** | Ordered, immutable log segment within a Kafka topic; unit of parallelism |
| **Offset** | Sequential integer ID for each message within a partition; consumers track position by offset |
| **Consumer Group** | Set of consumers sharing a topic subscription; each partition assigned to exactly one member |
| **Broker** | Kafka server that stores partitions and serves producers/consumers |
| **Replication Factor** | Number of copies of each partition across brokers (typically 3) |
| **ISR (In-Sync Replicas)** | Replicas fully caught up with leader; leader fails over only to ISR members |
| **DLQ (Dead Letter Queue)** | Destination for messages that fail processing N times; prevents poison-pill messages blocking queue |
| **Visibility Timeout** | SQS: time a message is hidden after being received; if not deleted within timeout, becomes visible again |
| **ACK / NACK** | RabbitMQ: acknowledgement (remove from queue) / negative ack (requeue or discard) |
| **TTL** | Time-to-live: max age before message is discarded or sent to DLQ |
| **Lag** | Consumer group offset lag = latest offset − consumer's committed offset; key health metric |
| **Compaction** | Kafka log compaction: keep only latest value per key; used for changelog / state topics |
| **Idempotent Producer** | Kafka producer setting that prevents duplicate messages on retry (enable.idempotence=true) |

## Delivery Semantics

| Semantic | Description | Risk | How to Achieve |
|----------|-------------|------|----------------|
| **At-most-once** | Message sent once; may be lost | Data loss | Fire-and-forget, no acks, no retry |
| **At-least-once** | Message delivered ≥1 time; may duplicate | Duplicate processing | Ack after processing; retry on failure |
| **Exactly-once** | Delivered exactly once | Hardest to implement | Kafka transactions + idempotent consumers; SQS FIFO with dedup ID |

**Practical advice:** Design consumers to be idempotent (safe to process duplicate messages) — this makes at-least-once semantics effectively exactly-once without the coordination overhead.

## Throughput Reference Numbers

| System | Typical Throughput | Latency (p99) | Notes |
|--------|--------------------|----------------|-------|
| Kafka | 1–10M msg/sec per cluster | <10ms | Depends on batch size, partitions |
| RabbitMQ | 20K–100K msg/sec | <1ms | Drops under persistence + acks |
| SQS Standard | ~3K msg/sec per queue (soft limit) | ~1ms–seconds | Auto-scales; batching helps |
| SQS FIFO | 3K msg/sec (300 msg/sec per msg group) | ~1ms | Hard limit; use msg group wisely |
| Redis Streams | 50K–500K msg/sec | <1ms | Memory-bound; no disk durability |

## When to Use Each

```
Need event replay / audit log / analytics pipeline?
    → Kafka

Need complex routing (topic exchange, fanout, headers)?
    → RabbitMQ

Need zero-ops, simple decoupling, serverless triggers?
    → SQS

Need low-latency, already using Redis, lightweight stream?
    → Redis Streams
```

### Kafka Partition Count Rule of Thumb
```
target_throughput / throughput_per_partition
= (e.g.) 1GB/s ÷ 10MB/s per partition = 100 partitions

Also consider: consumer parallelism = number of partitions
More partitions → more parallelism but higher election overhead
```

## Retention vs TTL

| Concept | System | Description |
|---------|--------|-------------|
| **Retention** | Kafka | Keep messages for N days/bytes regardless of consumption (`log.retention.hours`, `log.retention.bytes`) |
| **TTL** | RabbitMQ, Redis Streams | Message expires after N ms if not consumed (`x-message-ttl`, `MAXLEN`) |
| **Visibility Timeout** | SQS | Message hidden from other consumers during processing (default 30s, max 12h) |
| **Log Compaction** | Kafka | Instead of time/size, keep only latest message per key — useful for snapshots |

## Common Patterns

### Fan-Out
```
Producer → Topic → [Consumer Group A: Analytics]
                 → [Consumer Group B: Email service]
                 → [Consumer Group C: Audit log]
```

### Work Queue (Competing Consumers)
```
Producer → Queue → [Worker 1]
                 → [Worker 2]   ← each message processed by exactly one worker
                 → [Worker 3]
```

### Saga Choreography via Events
```
OrderService → order.created event
    ↓
PaymentService consumes → payment.processed event
    ↓
InventoryService consumes → inventory.reserved event
    ↓
ShippingService consumes → shipment.scheduled event
```

### Dead Letter Queue Flow
```
Consumer fails to process message
    → retry up to N times (exponential backoff)
    → on Nth failure: route to DLQ
    → DLQ consumer: alert, inspect, manual reprocess
```
