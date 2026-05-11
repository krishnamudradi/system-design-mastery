using SagaOrchestrator;

Console.WriteLine("=============================================================");
Console.WriteLine("  SAGA ORCHESTRATOR  —  Order Placement Demo");
Console.WriteLine("=============================================================\n");

// Shared "database" state so compensations can actually undo things.
bool inventoryReserved = false;
bool paymentCharged = false;
string orderId = $"ORD-{DateTime.UtcNow:yyyyMMddHHmmss}";

Console.WriteLine($"  Order ID : {orderId}");
Console.WriteLine($"  Items    : 3× Widget Pro\n");

// ── Helper to build and run a saga ────────────────────────────────────────────
async Task RunSaga(bool simulatePaymentFailure)
{
    Console.WriteLine(simulatePaymentFailure
        ? "[ Scenario: Payment FAILS — saga should roll back ]\n"
        : "[ Scenario: All steps SUCCEED ]\n");

    // Reset state for each run
    inventoryReserved = false;
    paymentCharged = false;

    var saga = new Orchestrator()

        .AddStep(
            name: "Reserve Inventory",
            action: async () =>
            {
                await Task.Delay(80); // simulate DB write
                inventoryReserved = true;
                Console.WriteLine($"             Inventory reserved for {orderId}");
            },
            compensate: async () =>
            {
                await Task.Delay(40);
                inventoryReserved = false;
                Console.WriteLine($"             Inventory reservation RELEASED for {orderId}");
            })

        .AddStep(
            name: "Charge Payment",
            action: async () =>
            {
                await Task.Delay(120); // simulate payment gateway call
                if (simulatePaymentFailure)
                    throw new InvalidOperationException("Card declined: insufficient funds");
                paymentCharged = true;
                Console.WriteLine($"             Payment charged for {orderId}");
            },
            compensate: async () =>
            {
                await Task.Delay(60);
                paymentCharged = false;
                Console.WriteLine($"             Payment REFUNDED for {orderId}");
            })

        .AddStep(
            name: "Send Confirmation",
            action: async () =>
            {
                await Task.Delay(50); // simulate email/SMS send
                Console.WriteLine($"             Confirmation email sent for {orderId}");
            },
            compensate: async () =>
            {
                // Emails can't truly be un-sent, but we log an attempt.
                await Task.Delay(20);
                Console.WriteLine($"             Cancellation notice sent for {orderId}");
            });

    var result = await saga.ExecuteAsync();

    Console.WriteLine();
    Console.WriteLine("  ── Final State ───────────────────────────────────────");
    Console.WriteLine($"  Saga result          : {(result.Success ? "SUCCESS" : "ROLLED BACK")}");
    Console.WriteLine($"  Inventory reserved?  : {inventoryReserved}");
    Console.WriteLine($"  Payment charged?     : {paymentCharged}");
    if (result.Error is not null)
        Console.WriteLine($"  Failure reason       : {result.Error.Message}");
}

// ── Run 1: Happy path ─────────────────────────────────────────────────────────
await RunSaga(simulatePaymentFailure: false);

Console.WriteLine();
Console.WriteLine("─────────────────────────────────────────────────────────────");
Console.WriteLine();

// ── Run 2: Payment fails → compensation triggered ─────────────────────────────
await RunSaga(simulatePaymentFailure: true);

Console.WriteLine();
Console.WriteLine("=============================================================");
Console.WriteLine("  Saga pattern ensures distributed transactions stay consistent");
Console.WriteLine("  by executing compensating actions on partial failure.");
Console.WriteLine("=============================================================");
