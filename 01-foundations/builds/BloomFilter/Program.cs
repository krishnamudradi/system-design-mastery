using BloomFilter;

Console.WriteLine("=============================================================");
Console.WriteLine("  BLOOM FILTER  —  URL Deduplication Demo");
Console.WriteLine("=============================================================\n");

const int knownUrlCount = 10_000;
const int probeUrlCount = 1_000;
const double targetFpr = 0.01; // 1 %

// ── Build filter ──────────────────────────────────────────────────────────────
var filter = new BloomFilter<string>(knownUrlCount, targetFpr);

Console.WriteLine($"  Configured for  : {knownUrlCount:N0} items");
Console.WriteLine($"  Target FP rate  : {targetFpr:P0}");
Console.WriteLine();

// ── Add 10 000 known URLs ─────────────────────────────────────────────────────
Console.WriteLine($"[ Step 1 ]  Adding {knownUrlCount:N0} known URLs …");
for (int i = 1; i <= knownUrlCount; i++)
    filter.Add($"https://example.com/page/{i}");

Console.WriteLine($"  Done. Filter contains {filter.Count:N0} items.");
Console.WriteLine($"  Estimated FP rate : {filter.FalsePositiveRate:P4}\n");

// ── Test 1 000 seen URLs — must have zero false negatives ─────────────────────
Console.WriteLine("[ Step 2 ]  Testing 1 000 KNOWN URLs (should all return true) …");
int misses = 0;
for (int i = 1; i <= 1_000; i++)
{
    if (!filter.Contains($"https://example.com/page/{i}"))
        misses++;
}
Console.WriteLine($"  False negatives : {misses}  (expected: 0)\n");

// ── Test 1 000 unseen URLs — measure false positives ─────────────────────────
Console.WriteLine($"[ Step 3 ]  Testing {probeUrlCount:N0} UNSEEN URLs …");
int falsePositives = 0;
for (int i = knownUrlCount + 1; i <= knownUrlCount + probeUrlCount; i++)
{
    if (filter.Contains($"https://example.com/page/{i}"))
        falsePositives++;
}
double actualFpr = (double)falsePositives / probeUrlCount;

Console.WriteLine($"  Unseen URLs tested  : {probeUrlCount:N0}");
Console.WriteLine($"  False positives     : {falsePositives}");
Console.WriteLine($"  Actual FP rate      : {actualFpr:P2}");
Console.WriteLine($"  Target FP rate      : {targetFpr:P2}");

// ── Summary ───────────────────────────────────────────────────────────────────
Console.WriteLine();
Console.WriteLine("[ Summary ]");
Console.WriteLine($"  Items stored       : {filter.Count:N0}");
Console.WriteLine($"  False negatives    : {misses}  ← must always be 0");
Console.WriteLine($"  False positives    : {falsePositives} / {probeUrlCount}  ({actualFpr:P2})");
Console.WriteLine($"  Theoretical rate   : {filter.FalsePositiveRate:P4}");
bool withinBounds = actualFpr <= targetFpr * 3;
Console.WriteLine($"  Within 3× target?  : {(withinBounds ? "YES" : "NO")}");

Console.WriteLine("\n=============================================================");
Console.WriteLine("  Bloom filters trade a small FP rate for huge memory savings.");
Console.WriteLine("=============================================================");
