# Day 20 — CQRS & Saga Pattern (Deep Dive)

## Key Concepts

### CQRS (Command Query Responsibility Segregation)

**Core idea:** Separate the write model (Commands) from the read model (Queries).

```
Command side:
  POST /orders → OrderService → Validates business rules → Writes to Command DB → Emits event

Query side:
  GET /orders/{id} → OrderQueryService → Reads from Query DB (denormalized) → Returns
```

**Why separate?**
- Write model: normalized, consistent, optimized for ACID writes
- Read model: denormalized, optimized for specific query patterns (no JOINs)
- Can scale read and write independently
- Can use different databases per side

**CQRS + Event Sourcing:**
```
Command → Aggregate validates → Events written to Event Store
Events → Projections → Read Model updated

Read Model: denormalized views for each query use case
```

**Projections:** Queries against the event log that build a specific view.

```csharp
// Command
public record PlaceOrderCommand(Guid CustomerId, List<OrderItem> Items);

// Event
public record OrderPlacedEvent(Guid OrderId, Guid CustomerId, decimal Total, DateTime At);

// Projection: Order status view
public class OrderStatusProjection
{
    public Dictionary<Guid, OrderStatus> Orders = new();
    
    public void Apply(OrderPlacedEvent e) => Orders[e.OrderId] = OrderStatus.Placed;
    public void Apply(OrderShippedEvent e) => Orders[e.OrderId] = OrderStatus.Shipped;
}
```

### Saga Pattern (Detailed)

**Problem:** How do you implement a multi-step business transaction across services without 2PC?

**Answer:** Saga — a sequence of local transactions with compensating transactions for rollback.

**Choreography Saga (event-driven):**
```
Step 1: OrderService     → PlaceOrder()    → emits OrderPlaced
Step 2: PaymentService   → ChargeCard()    → emits PaymentCharged (or PaymentFailed)
Step 3: InventoryService → ReserveStock()  → emits StockReserved (or StockFailed)
Step 4: ShippingService  → ScheduleShip() → emits ShipmentScheduled

On failure at Step 3:
  InventoryService emits StockFailed
  PaymentService hears StockFailed → RefundCard() → emits PaymentRefunded
  OrderService hears PaymentRefunded → CancelOrder()
```

**Orchestration Saga (state machine):**
```
SagaOrchestrator tracks state:
  PENDING → PAYMENT_PENDING → INVENTORY_PENDING → SHIPPING_PENDING → COMPLETED
                                               ↓ (failure)
                                         REFUNDING → CANCELLED
```

## Trade-offs

| Aspect | CQRS | Traditional |
|--------|------|------------|
| Read performance | Optimized per use case | Generic queries |
| Write performance | Separate, event-driven | Blocking writes |
| Consistency | Eventual (query side lags) | Strong |
| Complexity | High | Low |

## FAANG Interview Tips

- CQRS is overkill for simple CRUD — use it when reads and writes have genuinely different requirements
- Saga is the standard answer for "distributed transactions in microservices"
- Idempotency is critical in saga steps — a step may be retried
- Mention compensating transactions must also be idempotent

## Practice Questions

1. When should you use CQRS? What problem does it solve?
2. Design a CQRS architecture for a social media post system with millions of readers.
3. What is a compensating transaction? Give an example.
4. How do you ensure idempotency in saga steps?
5. Design a hotel booking saga. Identify all steps and compensating transactions.
