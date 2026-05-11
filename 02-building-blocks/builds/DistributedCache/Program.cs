using Microsoft.Extensions.Caching.Memory;
using DistributedCache;

Console.WriteLine("=============================================================");
Console.WriteLine("  CACHE-ASIDE PATTERN  —  DB Latency & TTL Expiry Demo");
Console.WriteLine("=============================================================\n");

// ── Setup ─────────────────────────────────────────────────────────────────────
using var memCache = new MemoryCache(new MemoryCacheOptions());
var store = new CacheAsideStore(memCache);

var rng = new Random(42);

// Simulated database: product catalogue
var database = new Dictionary<string, string>
{
    ["prod:001"] = "Widget Pro — $29.99",
    ["prod:002"] = "Gadget Elite — $59.99",
    ["prod:003"] = "Doohickey Basic — $9.99",
    ["prod:004"] = "Thingamajig Plus — $149.99",
    ["prod:005"] = "Whatchamacallit — $19.99",
};

var dbCallCount = 0;

// DB loader: simulates 200-400 ms DB round-trip
async Task<string?> LoadFromDb(string key)
{
    dbCallCount++;
    int latencyMs = rng.Next(200, 401);
    Console.WriteLine($"             [DB HIT]  key={key}  latency={latencyMs} ms");
    await Task.Delay(latencyMs);
    return database.TryGetValue(key, out var val) ? val : null;
}

// ── Part A: First-time reads (all cache misses) ───────────────────────────────
Console.WriteLine("[ Part A ]  First-time reads — all should be CACHE MISSES\n");

var sw = System.Diagnostics.Stopwatch.StartNew();

foreach (var key in database.Keys)
{
    var t = System.Diagnostics.Stopwatch.StartNew();
    var val = await store.GetOrSetAsync(key, () => LoadFromDb(key), ttl: TimeSpan.FromSeconds(3));
    t.Stop();
    Console.WriteLine($"  {key}  →  {val}  [{t.ElapsedMilliseconds} ms — MISS]");
}

sw.Stop();
Console.WriteLine($"\n  Hits: {store.Hits}   Misses: {store.Misses}   Total time: {sw.ElapsedMilliseconds} ms");

// ── Part B: Repeat reads (all cache hits) ─────────────────────────────────────
Console.WriteLine("\n─────────────────────────────────────────────────────────────");
Console.WriteLine("[ Part B ]  Repeat reads — all should be CACHE HITS (fast)\n");

sw.Restart();
foreach (var key in database.Keys)
{
    var t = System.Diagnostics.Stopwatch.StartNew();
    var val = await store.GetOrSetAsync(key, () => LoadFromDb(key), ttl: TimeSpan.FromSeconds(3));
    t.Stop();
    Console.WriteLine($"  {key}  →  {val}  [{t.ElapsedMilliseconds} ms — HIT]");
}
sw.Stop();
Console.WriteLine($"\n  Hits: {store.Hits}   Misses: {store.Misses}   Total time: {sw.ElapsedMilliseconds} ms");

// ── Part C: TTL expiry — wait 3.5 s then re-read ─────────────────────────────
Console.WriteLine("\n─────────────────────────────────────────────────────────────");
Console.WriteLine("[ Part C ]  Waiting 3.5 s for TTL expiry …\n");
await Task.Delay(3_500);

Console.WriteLine("  TTL expired. Re-reading prod:001 and prod:002:\n");

foreach (var key in new[] { "prod:001", "prod:002" })
{
    var t = System.Diagnostics.Stopwatch.StartNew();
    var val = await store.GetOrSetAsync(key, () => LoadFromDb(key), ttl: TimeSpan.FromSeconds(3));
    t.Stop();
    Console.WriteLine($"  {key}  →  {val}  [{t.ElapsedMilliseconds} ms — MISS after TTL]");
}

// ── Part D: Cache invalidation ────────────────────────────────────────────────
Console.WriteLine("\n─────────────────────────────────────────────────────────────");
Console.WriteLine("[ Part D ]  Explicit cache invalidation (write scenario)\n");

Console.WriteLine("  Simulating price update for prod:003 …");
database["prod:003"] = "Doohickey Basic — $7.99  [SALE]";
store.Invalidate("prod:003");
Console.WriteLine("  Cache entry invalidated.");

var updated = await store.GetOrSetAsync("prod:003", () => LoadFromDb("prod:003"), ttl: TimeSpan.FromSeconds(3));
Console.WriteLine($"  prod:003  →  {updated}  (fetched fresh from DB)");

// ── Summary ───────────────────────────────────────────────────────────────────
Console.WriteLine("\n=============================================================");
Console.WriteLine("  SUMMARY");
Console.WriteLine("─────────────────────────────────────────────────────────────");
Console.WriteLine($"  Total cache hits    : {store.Hits}");
Console.WriteLine($"  Total cache misses  : {store.Misses}");
Console.WriteLine($"  Total DB calls made : {dbCallCount}");
Console.WriteLine($"  Cache evictions     : {store.Evictions}");
Console.WriteLine("\n  Cache-aside eliminates repeated expensive DB round-trips.");
Console.WriteLine("  TTL and invalidation keep data fresh without stale reads.");
Console.WriteLine("=============================================================");
