using TimeSeriesStore;

Console.WriteLine("=== Time Series Store Demo ===");
Console.WriteLine();

var store = new InMemoryTimeSeriesStore();

// --- Ingest 10,000 data points (simulated CPU % metric, one per second for ~2.77 hours) ---
Console.WriteLine("--- Ingesting 10,000 metric data points (cpu_percent, 1s intervals) ---");
var rng = new Random(42);
var baseTime = new DateTimeOffset(2026, 1, 15, 9, 0, 0, TimeSpan.Zero);
double cpuValue = 30.0;

var sw = System.Diagnostics.Stopwatch.StartNew();
for (int i = 0; i < 10_000; i++)
{
    // Simulate realistic CPU with random walk
    cpuValue += rng.NextDouble() * 4 - 2;
    cpuValue = Math.Clamp(cpuValue, 5.0, 95.0);
    store.Append("cpu_percent", baseTime.AddSeconds(i), cpuValue);
}
sw.Stop();

Console.WriteLine($"  Ingested: 10,000 points in {sw.ElapsedMilliseconds}ms");
Console.WriteLine($"  Time range: {baseTime:HH:mm:ss} to {baseTime.AddSeconds(9999):HH:mm:ss} UTC");
Console.WriteLine($"  Partitions (hourly): {store.PartitionCount("cpu_percent")}");
Console.WriteLine();

// --- Query a time range (5 minutes) ---
Console.WriteLine("--- QueryRange: 09:10:00 to 09:15:00 (5 minutes) ---");
var rangeStart = baseTime.AddMinutes(10);
var rangeEnd   = baseTime.AddMinutes(15);
var points = store.QueryRange("cpu_percent", rangeStart, rangeEnd).ToList();
Console.WriteLine($"  Points returned: {points.Count}");
if (points.Count > 0)
{
    double avg = points.Average(p => p.Value);
    double min = points.Min(p => p.Value);
    double max = points.Max(p => p.Value);
    Console.WriteLine($"  Avg CPU: {avg:F2}%  Min: {min:F2}%  Max: {max:F2}%");
    Console.WriteLine($"  First: [{points[0].Timestamp:HH:mm:ss}] {points[0].Value:F2}%");
    Console.WriteLine($"  Last:  [{points[^1].Timestamp:HH:mm:ss}] {points[^1].Value:F2}%");
}

Console.WriteLine();

// --- Downsample to 1-minute buckets ---
Console.WriteLine("--- Downsample to 1-minute averages (09:00–09:10, first 10 minutes) ---");
var dsStart = baseTime;
var dsEnd   = baseTime.AddMinutes(10);
var buckets = store.Downsample("cpu_percent", dsStart, dsEnd, TimeSpan.FromMinutes(1)).ToList();

Console.WriteLine($"  Buckets returned: {buckets.Count}");
Console.WriteLine($"  {"Bucket",-25} {"Avg",8} {"Min",8} {"Max",8} {"Count",6}");
Console.WriteLine($"  {new string('-', 58)}");
foreach (var b in buckets)
{
    Console.WriteLine($"  {b.BucketStart:HH:mm:ss} UTC        {b.Avg,8:F2} {b.Min,8:F2} {b.Max,8:F2} {b.Count,6}");
}

Console.WriteLine();
Console.WriteLine("--- Stats ---");
Console.WriteLine($"  Total metric series: {store.SeriesCount}");
Console.WriteLine($"  Total data points:   {store.TotalPoints:N0}");

Console.WriteLine();
Console.WriteLine("Design Notes:");
Console.WriteLine("  - Append-only: no random writes; mimics LSM-tree write path");
Console.WriteLine("  - Hour-partitioned: efficient range scans skip irrelevant partitions");
Console.WriteLine("  - Downsample: reduces cardinality for long-range dashboard queries");
Console.WriteLine("  - Production: use InfluxDB, TimescaleDB, or Apache Druid");
Console.WriteLine("  - Compression: delta-delta encoding + XOR for float values (Gorilla paper)");
