namespace TimeSeriesStore;

/// <summary>
/// A single time-stamped data point.
/// </summary>
public readonly record struct DataPoint(DateTimeOffset Timestamp, double Value);

/// <summary>
/// Result of a downsampling bucket aggregation.
/// </summary>
public sealed class Bucket
{
    public DateTimeOffset BucketStart { get; init; }
    public DateTimeOffset BucketEnd   { get; init; }
    public double Avg   { get; init; }
    public double Min   { get; init; }
    public double Max   { get; init; }
    public int    Count { get; init; }
}

/// <summary>
/// In-memory, append-only time series store partitioned by hour.
///
/// Design decisions:
///   - Append-only: guarantees writes are O(1) amortized (List.Add).
///   - Hour-partitioned: QueryRange skips partitions outside [start, end].
///   - No deletes/updates: immutable log, consistent with TSDB design.
///   - Thread-safety: ReaderWriterLockSlim allows concurrent reads.
///
/// Production equivalents: InfluxDB, TimescaleDB, Apache Druid, Prometheus TSDB.
/// </summary>
public sealed class InMemoryTimeSeriesStore
{
    // Key: (seriesName, hourBucketKey)  Value: list of data points sorted by timestamp
    private readonly Dictionary<string, SortedDictionary<long, List<DataPoint>>> _series = new();
    private readonly System.Threading.ReaderWriterLockSlim _rwLock = new();

    public int SeriesCount
    {
        get { _rwLock.EnterReadLock(); try { return _series.Count; } finally { _rwLock.ExitReadLock(); } }
    }

    public long TotalPoints
    {
        get
        {
            _rwLock.EnterReadLock();
            try { return _series.Values.Sum(d => d.Values.Sum(l => (long)l.Count)); }
            finally { _rwLock.ExitReadLock(); }
        }
    }

    public int PartitionCount(string series)
    {
        _rwLock.EnterReadLock();
        try { return _series.TryGetValue(series, out var d) ? d.Count : 0; }
        finally { _rwLock.ExitReadLock(); }
    }

    /// <summary>
    /// Append a data point to a named series. Points must arrive in roughly ascending timestamp order
    /// (out-of-order within the same hour partition is handled; cross-hour out-of-order is silently accepted).
    /// </summary>
    public void Append(string seriesName, DateTimeOffset timestamp, double value)
    {
        long hourKey = ToHourKey(timestamp);

        _rwLock.EnterWriteLock();
        try
        {
            if (!_series.TryGetValue(seriesName, out var partitions))
            {
                partitions = new SortedDictionary<long, List<DataPoint>>();
                _series[seriesName] = partitions;
            }

            if (!partitions.TryGetValue(hourKey, out var partition))
            {
                partition = new List<DataPoint>(3600); // pre-size for 1 point/sec
                partitions[hourKey] = partition;
            }

            partition.Add(new DataPoint(timestamp, value));
        }
        finally
        {
            _rwLock.ExitWriteLock();
        }
    }

    /// <summary>
    /// Return all data points in [start, end] for the given series.
    /// </summary>
    public IEnumerable<DataPoint> QueryRange(string seriesName, DateTimeOffset start, DateTimeOffset end)
    {
        if (start > end) throw new ArgumentException("start must be <= end");

        _rwLock.EnterReadLock();
        try
        {
            if (!_series.TryGetValue(seriesName, out var partitions))
                yield break;

            long startHour = ToHourKey(start);
            long endHour   = ToHourKey(end);

            foreach (var (hourKey, points) in partitions)
            {
                if (hourKey < startHour || hourKey > endHour) continue;
                foreach (var point in points)
                {
                    if (point.Timestamp >= start && point.Timestamp <= end)
                        yield return point;
                }
            }
        }
        finally
        {
            _rwLock.ExitReadLock();
        }
    }

    /// <summary>
    /// Downsample data in [start, end] into fixed-size time buckets, computing avg/min/max per bucket.
    /// </summary>
    public IEnumerable<Bucket> Downsample(
        string seriesName,
        DateTimeOffset start,
        DateTimeOffset end,
        TimeSpan bucketSize)
    {
        if (bucketSize <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(bucketSize));

        var points = QueryRange(seriesName, start, end).ToList();

        DateTimeOffset bucketStart = start;
        while (bucketStart < end)
        {
            DateTimeOffset bucketEnd = bucketStart + bucketSize;
            var inBucket = points.Where(p => p.Timestamp >= bucketStart && p.Timestamp < bucketEnd).ToList();

            if (inBucket.Count > 0)
            {
                yield return new Bucket
                {
                    BucketStart = bucketStart,
                    BucketEnd   = bucketEnd,
                    Avg   = inBucket.Average(p => p.Value),
                    Min   = inBucket.Min(p => p.Value),
                    Max   = inBucket.Max(p => p.Value),
                    Count = inBucket.Count,
                };
            }

            bucketStart = bucketEnd;
        }
    }

    /// <summary>Convert a timestamp to a sortable hour-granularity long key.</summary>
    private static long ToHourKey(DateTimeOffset ts)
    {
        // Truncate to hour: YYYYMMDDHH as long
        var utc = ts.ToUniversalTime();
        return utc.Year * 1_000_000L + utc.Month * 10_000L + utc.Day * 100L + utc.Hour;
    }
}
