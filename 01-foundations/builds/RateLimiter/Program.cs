using RateLimiter;

Console.WriteLine("=============================================================");
Console.WriteLine("  RATE LIMITER  —  Token Bucket + Sliding Window Demo");
Console.WriteLine("=============================================================\n");

const int limit = 10;                         // 10 requests per second
const int burstRequests = 100;               // incoming burst

// ─────────────────────────────────────────────────────────────────────────────
// PART A: Token Bucket
// ─────────────────────────────────────────────────────────────────────────────
Console.WriteLine("[ Part A ]  Token Bucket  (capacity=10, refill=10 tok/s)\n");

var tokenBucket = new TokenBucketLimiter(capacity: limit, refillRatePerSecond: limit);

int tbAllowed = 0, tbRejected = 0;

Console.WriteLine($"  Firing {burstRequests} requests instantly …\n");
for (int i = 1; i <= burstRequests; i++)
{
    bool ok = tokenBucket.TryConsume();
    if (ok) tbAllowed++; else tbRejected++;

    if (i <= 15 || i == burstRequests)
        Console.WriteLine($"  [{i,3}]  {(ok ? "ALLOWED " : "REJECTED")}   tokens≈{tokenBucket.AvailableTokens:F1}");
    else if (i == 16)
        Console.WriteLine("   … (remaining requests omitted for brevity) …");
}

Console.WriteLine($"\n  Result  →  Allowed: {tbAllowed}   Rejected: {tbRejected}");
Console.WriteLine($"  (Burst of {limit} consumed immediately; rest rejected until refill)\n");

// Wait 1 second so the bucket refills, then retry
Console.WriteLine("  Waiting 1 second for refill …");
System.Threading.Thread.Sleep(1_100);

Console.WriteLine($"  Tokens after 1 s ≈ {tokenBucket.AvailableTokens:F1}");
bool afterWait = tokenBucket.TryConsume();
Console.WriteLine($"  Request after refill: {(afterWait ? "ALLOWED" : "REJECTED")}");

// ─────────────────────────────────────────────────────────────────────────────
// PART B: Sliding Window
// ─────────────────────────────────────────────────────────────────────────────
Console.WriteLine("\n─────────────────────────────────────────────────────────────");
Console.WriteLine("[ Part B ]  Sliding Window  (max=10 req / 1 s window)\n");

var slidingWindow = new SlidingWindowLimiter(maxRequests: limit, window: TimeSpan.FromSeconds(1));

int swAllowed = 0, swRejected = 0;

Console.WriteLine($"  Firing {burstRequests} requests instantly …\n");
for (int i = 1; i <= burstRequests; i++)
{
    bool ok = slidingWindow.IsAllowed();
    if (ok) swAllowed++; else swRejected++;

    if (i <= 15 || i == burstRequests)
        Console.WriteLine($"  [{i,3}]  {(ok ? "ALLOWED " : "REJECTED")}   in-window={slidingWindow.CurrentCount}");
    else if (i == 16)
        Console.WriteLine("   … (remaining requests omitted for brevity) …");
}

Console.WriteLine($"\n  Result  →  Allowed: {swAllowed}   Rejected: {swRejected}");
Console.WriteLine("  (No burst: window is strict — exactly 10 per second)\n");

Console.WriteLine("  Waiting 1.1 seconds for window to slide …");
System.Threading.Thread.Sleep(1_100);

bool swAfter = slidingWindow.IsAllowed();
Console.WriteLine($"  Request after window slide: {(swAfter ? "ALLOWED" : "REJECTED")}");

// ─────────────────────────────────────────────────────────────────────────────
// Summary
// ─────────────────────────────────────────────────────────────────────────────
Console.WriteLine("\n=============================================================");
Console.WriteLine("  COMPARISON SUMMARY");
Console.WriteLine("─────────────────────────────────────────────────────────────");
Console.WriteLine($"  {"Algorithm",-20}  {"Allowed",8}  {"Rejected",8}");
Console.WriteLine($"  {new string('-', 20)}  {new string('-', 8)}  {new string('-', 8)}");
Console.WriteLine($"  {"Token Bucket",-20}  {tbAllowed,8}  {tbRejected,8}");
Console.WriteLine($"  {"Sliding Window",-20}  {swAllowed,8}  {swRejected,8}");
Console.WriteLine("\n  Token Bucket allows initial burst up to capacity.");
Console.WriteLine("  Sliding Window enforces a hard rolling limit — no burst.");
Console.WriteLine("=============================================================");
