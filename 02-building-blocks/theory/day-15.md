# Day 15 — Messaging Systems: Kafka, RabbitMQ & SQS

## Key Concepts

### Why Message Queues?
- **Decoupling**: Producer doesn't know about consumers
- **Load leveling**: Absorb traffic spikes
- **Reliability**: Retry on consumer failure
- **Fan-out**: One message → many consumers

### Apache Kafka

**Architecture:**
- **Topic**: Named stream of records
- **Partition**: Ordered, immutable log within a topic
- **Producer**: Writes to partitions (key-based or round-robin)
- **Consumer Group**: Multiple consumers sharing topic partitions
- **Offset**: Position in partition log
- **Broker**: Kafka server
- **Zookeeper/KRaft**: Cluster metadata management

```
Topic: user-events
  Partition 0: [msg0][msg1][msg2]... → Consumer A
  Partition 1: [msg0][msg1][msg2]... → Consumer B
  Partition 2: [msg0][msg1][msg2]... → Consumer C
```

**Key properties:**
- Durable: messages persisted to disk (configurable retention)
- Replayable: consumers can re-read from any offset
- High throughput: 100K+ msg/s per broker
- Ordered: within a partition (not across partitions)

**Use Kafka when:**
- Need event replay / audit log
- Multiple independent consumers of same stream
- High throughput streaming
- Event sourcing / CQRS event store

### RabbitMQ

**Architecture:**
- **Exchange**: Receives messages, routes to queues (direct, fanout, topic, headers)
- **Queue**: Holds messages until consumed
- **Binding**: Rule connecting exchange to queue
- **Consumer**: Pulls from queue (push model with ACK)

**Exchange types:**
| Type | Routing | Use Case |
|------|---------|---------|
| Direct | Exact routing key | Task queues, specific routing |
| Fanout | All bound queues | Notifications, broadcast |
| Topic | Pattern matching (*.logs.#) | Filtered routing |
| Headers | Message headers | Complex routing rules |

**Use RabbitMQ when:**
- Complex routing logic needed
- Priority queues required
- Dead Letter Queue (DLQ) with retry logic
- Task queues with work distribution

### AWS SQS

**Types:**
- **Standard**: At-least-once, best-effort ordering, nearly unlimited throughput
- **FIFO**: Exactly-once, strict ordering, 3,000 msg/s with batching

**Visibility timeout**: Message hidden from other consumers while being processed. If not deleted in time, becomes visible again (retry).

**Dead Letter Queue**: Messages that fail after N retries go to DLQ for investigation.

## Trade-offs

| Aspect | Kafka | RabbitMQ | SQS |
|--------|-------|----------|-----|
| **Throughput** | Very high (100K+/s) | Moderate (20–50K/s) | High (managed) |
| **Replay** | Yes (retention) | No (consumed = gone) | No |
| **Ordering** | Per-partition | Per-queue | FIFO only |
| **Routing** | Topic/partition | Complex exchange | Simple |
| **Ops overhead** | High | Medium | None (managed) |
| **Best for** | Streaming, audit, replay | Task queues, complex routing | AWS-native async |

## Real-World Examples

- **LinkedIn**: Built Kafka — uses for activity feeds, metrics, logs (trillions of msgs/day)
- **Uber**: Uses Kafka for real-time trip events, driver location updates
- **Airbnb**: RabbitMQ for email/notification task queues
- **Netflix**: Kafka for viewing events → recommendation engine

## FAANG Interview Tips

- Kafka = durable log with replay. RabbitMQ = smart broker with routing.
- Consumer group parallelism: `consumers ≤ partitions` (extra consumers idle)
- Kafka compacted topics: keeps only latest value per key (like a KV store in a log)
- At-least-once vs exactly-once: Kafka 0.11+ supports exactly-once with idempotent producers

## Practice Questions

1. When would you choose Kafka over RabbitMQ? Give a concrete scenario.
2. How does Kafka achieve high throughput? What is the role of partitions?
3. Design a notification system using either Kafka or RabbitMQ. Justify your choice.
4. What happens when a Kafka consumer is slow? How do you handle consumer lag?
5. How do you guarantee message ordering in Kafka across multiple producers?
