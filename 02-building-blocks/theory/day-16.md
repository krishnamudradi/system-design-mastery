# Day 16 — Event-Driven Architecture & Pub-Sub

## Key Concepts

### Event-Driven Architecture (EDA)
Services communicate by emitting and reacting to events rather than direct calls.

**Event types:**
- **Event Notification**: "Something happened" (small payload, no data)
- **Event-Carried State Transfer**: Full state in the event (no need to call back)
- **Event Sourcing**: Events are the source of truth (rebuild state by replaying)

### Pub-Sub Pattern

```
Publisher → [Topic/Channel] → Subscriber A
                           → Subscriber B
                           → Subscriber C
```

**Vs Message Queue:**
- Queue: point-to-point, message consumed by ONE consumer
- Pub-Sub: one message delivered to ALL subscribers

### Event Sourcing
Store all state changes as an immutable sequence of events.

```
Events: [UserCreated] → [EmailChanged] → [Subscribed] → [Unsubscribed]
Current state = replay all events from beginning
Snapshot: save state at checkpoint, replay from there
```

**Pros:** Complete audit trail, time travel (query past state), event replay for new features
**Cons:** Event schema evolution hard, eventual consistency, complex queries (use projections)

### CQRS (Command Query Responsibility Segregation)
Separate read and write models.

```
Write side: Command → CommandHandler → Aggregate → Events → Event Store
Read side:  Events → Projection → Read Model → Query
```

**Benefits:** Optimize read/write independently. Read model can be denormalized for queries.

### Choreography vs Orchestration

| Aspect | Choreography | Orchestration |
|--------|-------------|---------------|
| **Control** | Distributed (each service reacts) | Central (orchestrator directs) |
| **Coupling** | Loose | Tighter (to orchestrator) |
| **Visibility** | Hard to see flow | Easy to see flow |
| **Failure** | Hard to debug | Central point of failure |
| **Example** | Kafka events each service reacts | Saga orchestrator, Step Functions |

## Trade-offs

| Aspect | EDA | Request-Response |
|--------|-----|-----------------|
| **Coupling** | Loose | Tight |
| **Latency** | Async (higher) | Sync (lower) |
| **Resilience** | High (producer unaffected by consumer fail) | Low (chain failure) |
| **Debugging** | Hard (events scattered) | Easy (call stack) |
| **Consistency** | Eventual | Easier to achieve strong |

## Real-World Examples

- **Amazon**: Order placed → event → payment, inventory, shipping services react independently
- **Stripe**: Webhook events notify partners of payment state changes
- **Shopify**: Order events fan out to fraud detection, fulfillment, analytics

## FAANG Interview Tips

- Event-driven = loose coupling + async + replay capability
- Mention idempotent consumers: events may be delivered more than once (at-least-once)
- Outbox pattern: write event to DB in same transaction as state change → reliably publish to broker
- Dead letter queue: failed event processing → DLQ → human review or retry

## Practice Questions

1. What is the difference between event notification and event-carried state transfer?
2. Design an order processing system using event-driven architecture.
3. How do you ensure idempotency when processing events that may be delivered more than once?
4. Compare choreography and orchestration for a multi-step payment workflow.
5. What is the Outbox pattern and why is it needed?
