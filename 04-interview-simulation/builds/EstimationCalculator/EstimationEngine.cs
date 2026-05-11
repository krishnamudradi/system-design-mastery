namespace EstimationCalculator;

/// <summary>
/// All system estimation calculations in one place.
/// Uses named constants so the math is transparent and interview-ready.
/// </summary>
public sealed class EstimationEngine
{
    // --- Named constants (memorize these for interviews) ---
    public const long   SECONDS_PER_DAY    = 86_400;
    public const long   SECONDS_PER_YEAR   = 31_536_000;
    public const long   BYTES_PER_KB       = 1_024;
    public const long   BYTES_PER_MB       = 1_024 * 1_024;
    public const long   BYTES_PER_GB       = 1_024L * 1_024 * 1_024;
    public const long   BYTES_PER_TB       = 1_024L * 1_024 * 1_024 * 1_024;
    public const long   BYTES_PER_PB       = 1_024L * 1_024 * 1_024 * 1_024 * 1_024;
    public const double HOT_DATA_FRACTION  = 0.20;   // 80/20 rule: 20% of data gets 80% of reads
    public const int    QPS_PER_SERVER     = 1_000;  // Conservative: 1K QPS per 8-core server
    public const double REPLICATION_FACTOR = 3.0;    // Standard: 3 replicas for durability

    private readonly long   _dau;
    private readonly double _readsPerDay;
    private readonly double _writesPerDay;
    private readonly long   _avgObjectBytes;
    private readonly double _peakMultiplier;
    private readonly int    _retentionYears;

    public EstimationEngine(
        long   dau,
        double readsPerDay,
        double writesPerDay,
        long   avgObjectBytes,
        double peakMultiplier = 3.0,
        int    retentionYears = 3)
    {
        if (dau <= 0)            throw new ArgumentOutOfRangeException(nameof(dau));
        if (readsPerDay < 0)     throw new ArgumentOutOfRangeException(nameof(readsPerDay));
        if (writesPerDay < 0)    throw new ArgumentOutOfRangeException(nameof(writesPerDay));
        if (avgObjectBytes <= 0) throw new ArgumentOutOfRangeException(nameof(avgObjectBytes));
        if (peakMultiplier < 1)  throw new ArgumentOutOfRangeException(nameof(peakMultiplier));
        if (retentionYears <= 0) throw new ArgumentOutOfRangeException(nameof(retentionYears));

        _dau            = dau;
        _readsPerDay    = readsPerDay;
        _writesPerDay   = writesPerDay;
        _avgObjectBytes = avgObjectBytes;
        _peakMultiplier = peakMultiplier;
        _retentionYears = retentionYears;
    }

    public EstimationResult Calculate()
    {
        // QPS
        double totalReadsPerDay  = _dau * _readsPerDay;
        double totalWritesPerDay = _dau * _writesPerDay;
        long readQps   = (long)(totalReadsPerDay  / SECONDS_PER_DAY);
        long writeQps  = (long)(totalWritesPerDay / SECONDS_PER_DAY);
        long peakRead  = (long)(readQps  * _peakMultiplier);
        long peakWrite = (long)(writeQps * _peakMultiplier);

        // Storage (new writes only: write volume * object size)
        long dataPerDayBytes  = (long)(totalWritesPerDay * _avgObjectBytes);
        long dataPerYearBytes = dataPerDayBytes * 365;
        long rawStorage       = dataPerYearBytes * _retentionYears;
        long totalStorage     = (long)(rawStorage * REPLICATION_FACTOR); // 3x replication

        // Bandwidth
        long readBw  = readQps  * _avgObjectBytes;
        long writeBw = writeQps * _avgObjectBytes;

        // Cache size (hot data = 20% of daily active data)
        long cacheSize = (long)(dataPerDayBytes * HOT_DATA_FRACTION);

        // Server estimate (based on peak read QPS as the likely bottleneck)
        int servers = (int)Math.Ceiling(peakRead / (double)QPS_PER_SERVER);
        servers = Math.Max(servers, 2); // minimum 2 for HA

        return new EstimationResult(
            DAU:                       _dau,
            ReadsPerUserPerDay:        _readsPerDay,
            WritesPerUserPerDay:       _writesPerDay,
            AvgObjectBytes:            _avgObjectBytes,
            ReadQps:                   readQps,
            WriteQps:                  writeQps,
            PeakReadQps:               peakRead,
            PeakWriteQps:              peakWrite,
            DataPerDayBytes:           dataPerDayBytes,
            DataPerYearBytes:          dataPerYearBytes,
            TotalStorageBytes:         totalStorage,
            ReadBandwidthBytesPerSec:  readBw,
            WriteBandwidthBytesPerSec: writeBw,
            CacheSizeBytes:            cacheSize,
            EstimatedServers:          servers);
    }
}

/// <summary>Immutable result record from a single estimation run.</summary>
public sealed record EstimationResult(
    long   DAU,
    double ReadsPerUserPerDay,
    double WritesPerUserPerDay,
    long   AvgObjectBytes,
    long   ReadQps,
    long   WriteQps,
    long   PeakReadQps,
    long   PeakWriteQps,
    long   DataPerDayBytes,
    long   DataPerYearBytes,
    long   TotalStorageBytes,
    long   ReadBandwidthBytesPerSec,
    long   WriteBandwidthBytesPerSec,
    long   CacheSizeBytes,
    int    EstimatedServers)
{
    public double ReadToWriteRatio =>
        WriteQps == 0 ? double.PositiveInfinity : (double)ReadQps / WriteQps;
}
