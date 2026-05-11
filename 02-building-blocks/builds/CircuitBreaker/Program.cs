using CircuitBreaker;

Console.WriteLine("=============================================================");
Console.WriteLine("  CIRCUIT BREAKER  —  Flaky Service Recovery Demo");
Console.WriteLine("=============================================================\n");

var rng = new Random(42);
int callNumber = 0;

// Simulate a flaky external service: fails 80 % of the time for calls 1-5,
// then recovers after the circuit has been open for 2 seconds.
DateTime? circuitOpenedAt = null;

async Task<string> FlakyService()
{
    callNumber++;
    await Task.Delay(20); // simulate network latency

    bool shouldFail = circuitOpenedAt is null   // still failing before recovery
                        ? rng.NextDouble() < 0.8
                        : DateTime.UtcNow - circuitOpenedAt < TimeSpan.FromSeconds(2);

    if (shouldFail)
        throw new HttpRequestException($"Service error on call #{callNumber}");

    return $"OK from call #{callNumber}";
}

// Circuit: opens after 3 consecutive failures, probes after 2 s.
var cb = new CircuitBreaker<HttpRequestException>(
    failureThreshold: 3,
    openTimeout: TimeSpan.FromSeconds(2));

cb.StateChanged += (from, to) =>
{
    Console.WriteLine();
    Console.WriteLine($"  *** CIRCUIT STATE CHANGED: {from} → {to} ***");
    if (to == CircuitState.Open)
        circuitOpenedAt = DateTime.UtcNow;
    Console.WriteLine();
};

async Task Invoke(string label)
{
    try
    {
        var result = await cb.ExecuteAsync(() => FlakyService());
        Console.WriteLine($"  {label,-22}  [{cb.State,-8}]  SUCCESS : {result}");
    }
    catch (CircuitBreakerOpenException ex)
    {
        Console.WriteLine($"  {label,-22}  [{cb.State,-8}]  SHORT-CIRCUIT : {ex.Message}");
    }
    catch (HttpRequestException ex)
    {
        Console.WriteLine($"  {label,-22}  [{cb.State,-8}]  FAILURE (failures={cb.FailureCount}) : {ex.Message}");
    }
}

// ── Phase 1: Trigger failures to open the circuit ─────────────────────────────
Console.WriteLine("[ Phase 1 ]  Firing 8 requests — service fails most of the time\n");
for (int i = 1; i <= 8; i++)
    await Invoke($"Request {i,2}");

// ── Phase 2: While circuit is open, calls are short-circuited ─────────────────
Console.WriteLine("\n[ Phase 2 ]  Firing 3 more requests while circuit is Open\n");
for (int i = 9; i <= 11; i++)
    await Invoke($"Request {i,2}");

// ── Phase 3: Wait for open timeout, then let service recover ──────────────────
Console.WriteLine("\n[ Phase 3 ]  Waiting 2.5 s for Open timeout → HalfOpen probe …\n");
await Task.Delay(2_500);

// Service is "recovered" now (circuitOpenedAt is set and 2 s have passed)
for (int i = 12; i <= 16; i++)
    await Invoke($"Request {i,2}");

// ── Summary ───────────────────────────────────────────────────────────────────
Console.WriteLine("\n=============================================================");
Console.WriteLine($"  Final state: {cb.State}");
Console.WriteLine("  Circuit Breaker prevented cascade failures during outage.");
Console.WriteLine("=============================================================");
