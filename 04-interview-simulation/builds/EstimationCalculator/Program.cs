using EstimationCalculator;

Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.WriteLine("╔══════════════════════════════════════════════════════╗");
Console.WriteLine("║       SYSTEM DESIGN ESTIMATION CALCULATOR           ║");
Console.WriteLine("║           Napkin Math Made Precise                  ║");
Console.WriteLine("╚══════════════════════════════════════════════════════╝");
Console.WriteLine();
Console.WriteLine("Enter your system parameters:");
Console.WriteLine();

static long PromptLong(string prompt, long defaultVal)
{
    Console.Write($"  {prompt} [{defaultVal:N0}]: ");
    string input = Console.ReadLine() ?? string.Empty;
    return long.TryParse(input.Replace(",", ""), out long v) ? v : defaultVal;
}

static double PromptDouble(string prompt, double defaultVal)
{
    Console.Write($"  {prompt} [{defaultVal}]: ");
    string input = Console.ReadLine() ?? string.Empty;
    return double.TryParse(input, out double v) ? v : defaultVal;
}

long   dau            = PromptLong(  "Daily Active Users (DAU)",                    10_000_000);
double readsPerDay    = PromptDouble("Avg reads per user per day",                  10.0);
double writesPerDay   = PromptDouble("Avg writes per user per day",                  1.0);
long   avgObjBytes    = PromptLong(  "Avg object/record size in bytes",                   500);
double peakMultiplier = PromptDouble("Peak traffic multiplier (default 3x)",              3.0);
int    retentionYears = (int)PromptLong("Data retention in years",                          3);

Console.WriteLine();
Console.WriteLine("Computing...");
Console.WriteLine();

var engine = new EstimationEngine(
    dau:            dau,
    readsPerDay:    readsPerDay,
    writesPerDay:   writesPerDay,
    avgObjectBytes: avgObjBytes,
    peakMultiplier: peakMultiplier,
    retentionYears: retentionYears);

var result = engine.Calculate();

// --- Print formatted table ---
int w = 55;
string line = new string('─', w);
Console.WriteLine($"┌{line}┐");
Console.WriteLine($"│{"ESTIMATION RESULTS".PadLeft(36).PadRight(55)}│");
Console.WriteLine($"├{line}┤");

void Row(string label, string value)
    => Console.WriteLine($"│  {label,-30} {value,21}  │");

Row("Daily Active Users (DAU)",     $"{result.DAU:N0}");
Row("Reads / user / day",           $"{result.ReadsPerUserPerDay:N1}");
Row("Writes / user / day",          $"{result.WritesPerUserPerDay:N1}");
Row("Avg object size",              $"{FormatBytes(result.AvgObjectBytes)}");
Console.WriteLine($"├{line}┤");
Row("Read QPS (avg)",               $"{result.ReadQps:N0} req/s");
Row("Write QPS (avg)",              $"{result.WriteQps:N0} req/s");
Row("Read QPS (peak)",              $"{result.PeakReadQps:N0} req/s");
Row("Write QPS (peak)",             $"{result.PeakWriteQps:N0} req/s");
Console.WriteLine($"├{line}┤");
Row("New data / day",               FormatBytes(result.DataPerDayBytes));
Row("New data / year",              FormatBytes(result.DataPerYearBytes));
Row($"Total storage ({retentionYears}yr)",  FormatBytes(result.TotalStorageBytes));
Console.WriteLine($"├{line}┤");
Row("Read bandwidth / s",           $"{FormatBytes(result.ReadBandwidthBytesPerSec)}/s");
Row("Write bandwidth / s",          $"{FormatBytes(result.WriteBandwidthBytesPerSec)}/s");
Console.WriteLine($"├{line}┤");
Row("Cache size (20% hot data)",    FormatBytes(result.CacheSizeBytes));
Row("Estimated servers (8-core)",   $"~{result.EstimatedServers} servers");
Console.WriteLine($"└{line}┘");

Console.WriteLine();
Console.WriteLine("Rule of Thumb Checks:");
Console.WriteLine($"  Read-to-Write ratio:  {result.ReadToWriteRatio:F1}:1  " +
    (result.ReadToWriteRatio > 10 ? "(read-heavy — use read replicas + caching)" :
     result.ReadToWriteRatio < 1  ? "(write-heavy — use write-optimized DB like Cassandra)" :
                                    "(balanced — standard RDBMS or document store)"));
Console.WriteLine($"  Cache hit assumption: 80% (Pareto principle)");
Console.WriteLine($"  Peak multiplier:      {peakMultiplier}x (adjust based on traffic pattern)");
Console.WriteLine();
Console.WriteLine("Tech Recommendations:");
if (result.WriteQps > 50_000) Console.WriteLine("  - High write QPS: consider Cassandra, DynamoDB, or Kafka ingestion");
if (result.TotalStorageBytes > 1L << 40)  Console.WriteLine("  - >1 TB storage: plan for sharding or distributed object store");
if (result.ReadQps > 10_000) Console.WriteLine("  - High read QPS: add Redis caching layer + read replicas");
if (result.PeakReadQps > 100_000) Console.WriteLine("  - >100K peak read QPS: CDN for static content, horizontal scaling");

static string FormatBytes(long bytes)
{
    string[] units = ["B", "KB", "MB", "GB", "TB", "PB"];
    double v = bytes;
    int u = 0;
    while (v >= 1024 && u < units.Length - 1) { v /= 1024; u++; }
    return $"{v:F1} {units[u]}";
}
