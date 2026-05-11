using EventBus;

Console.WriteLine("=============================================================");
Console.WriteLine("  IN-MEMORY EVENT BUS  —  Pub/Sub Demo");
Console.WriteLine("=============================================================\n");

var bus = new InMemoryEventBus();

// ── Subscribe handlers ────────────────────────────────────────────────────────

// OrderCreated — two subscribers
bus.Subscribe<OrderCreated>(async order =>
{
    await Task.Delay(10);
    Console.WriteLine($"  [InventoryService ] Order {order.OrderId}: reserving stock …");
});

bus.Subscribe<OrderCreated>(async order =>
{
    await Task.Delay(20);
    Console.WriteLine($"  [NotificationSvc  ] Order {order.OrderId}: sending 'order received' email to {order.CustomerId}");
});

// UserRegistered — two subscribers
bus.Subscribe<UserRegistered>(async user =>
{
    await Task.Delay(10);
    Console.WriteLine($"  [EmailService     ] Welcome email sent to {user.Email}");
});

bus.Subscribe<UserRegistered>(async user =>
{
    await Task.Delay(15);
    Console.WriteLine($"  [AnalyticsService ] New user tracked: {user.UserId} ({user.DisplayName})");
});

// PaymentProcessed — one subscriber
bus.Subscribe<PaymentProcessed>(async payment =>
{
    await Task.Delay(10);
    string icon = payment.Status == "Succeeded" ? "SUCCESS" : "FAILED ";
    Console.WriteLine($"  [LedgerService    ] Payment {payment.PaymentId} [{icon}]: ${payment.Amount:F2} for order {payment.OrderId}");
});

Console.WriteLine("[ Subscribers registered ]\n");
Console.WriteLine($"  OrderCreated     : {bus.SubscriberCount<OrderCreated>()} subscriber(s)");
Console.WriteLine($"  UserRegistered   : {bus.SubscriberCount<UserRegistered>()} subscriber(s)");
Console.WriteLine($"  PaymentProcessed : {bus.SubscriberCount<PaymentProcessed>()} subscriber(s)");

// ── Publish events ────────────────────────────────────────────────────────────
Console.WriteLine("\n─────────────────────────────────────────────────────────────");
Console.WriteLine("[ Publishing: OrderCreated ]\n");

await bus.PublishAsync(new OrderCreated(
    OrderId: "ORD-20240510-001",
    CustomerId: "CUST-42",
    TotalAmount: 149.99m,
    CreatedAt: DateTime.UtcNow));

Console.WriteLine("\n─────────────────────────────────────────────────────────────");
Console.WriteLine("[ Publishing: UserRegistered ]\n");

await bus.PublishAsync(new UserRegistered(
    UserId: "USR-007",
    Email: "alice@example.com",
    DisplayName: "Alice Smith",
    RegisteredAt: DateTime.UtcNow));

Console.WriteLine("\n─────────────────────────────────────────────────────────────");
Console.WriteLine("[ Publishing: PaymentProcessed (Succeeded) ]\n");

await bus.PublishAsync(new PaymentProcessed(
    PaymentId: "PAY-55551",
    OrderId: "ORD-20240510-001",
    Amount: 149.99m,
    Status: "Succeeded",
    ProcessedAt: DateTime.UtcNow));

Console.WriteLine("\n─────────────────────────────────────────────────────────────");
Console.WriteLine("[ Publishing: PaymentProcessed (Failed) ]\n");

await bus.PublishAsync(new PaymentProcessed(
    PaymentId: "PAY-55552",
    OrderId: "ORD-20240510-002",
    Amount: 89.00m,
    Status: "Failed",
    ProcessedAt: DateTime.UtcNow));

Console.WriteLine("\n─────────────────────────────────────────────────────────────");
Console.WriteLine("[ Publishing: second OrderCreated ]\n");

await bus.PublishAsync(new OrderCreated(
    OrderId: "ORD-20240510-003",
    CustomerId: "CUST-99",
    TotalAmount: 299.00m,
    CreatedAt: DateTime.UtcNow));

Console.WriteLine("\n=============================================================");
Console.WriteLine("  All events dispatched. Each subscriber handled its events");
Console.WriteLine("  independently and concurrently — no coupling between services.");
Console.WriteLine("=============================================================");
