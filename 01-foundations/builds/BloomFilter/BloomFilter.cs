using System.Collections;

namespace BloomFilter;

/// <summary>
/// Space-efficient probabilistic data structure that answers "definitely not in
/// set" or "probably in set".  False negatives are impossible; false positives
/// occur at a configurable rate.
/// </summary>
/// <typeparam name="T">Type of items to track.</typeparam>
public sealed class BloomFilter<T>
{
    private readonly BitArray _bits;
    private readonly int _hashCount;
    private readonly int _bitCount;
    private int _itemsAdded;

    /// <summary>Number of items added so far.</summary>
    public int Count => _itemsAdded;

    /// <summary>Estimated current false-positive probability.</summary>
    public double FalsePositiveRate =>
        _itemsAdded == 0
            ? 0.0
            : Math.Pow(1 - Math.Exp(-(double)_hashCount * _itemsAdded / _bitCount), _hashCount);

    /// <param name="capacity">Expected number of items.</param>
    /// <param name="errorRate">Target false-positive rate (e.g. 0.01 = 1%).</param>
    public BloomFilter(int capacity, double errorRate = 0.01)
    {
        if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
        if (errorRate is <= 0 or >= 1) throw new ArgumentOutOfRangeException(nameof(errorRate));

        // Optimal bit count:  m = -n*ln(p) / (ln(2)^2)
        _bitCount = (int)Math.Ceiling(-capacity * Math.Log(errorRate) / (Math.Log(2) * Math.Log(2)));
        _bitCount = Math.Max(_bitCount, 1);

        // Optimal hash count:  k = (m/n) * ln(2)
        _hashCount = (int)Math.Ceiling((double)_bitCount / capacity * Math.Log(2));
        _hashCount = Math.Max(_hashCount, 1);

        _bits = new BitArray(_bitCount);
    }

    /// <summary>Add an item to the filter.</summary>
    public void Add(T item)
    {
        foreach (int index in GetIndexes(item))
            _bits[index] = true;

        _itemsAdded++;
    }

    /// <summary>
    /// Returns <c>false</c> if the item is definitely not present.
    /// Returns <c>true</c> if the item is probably present.
    /// </summary>
    public bool Contains(T item)
    {
        foreach (int index in GetIndexes(item))
        {
            if (!_bits[index])
                return false;
        }
        return true;
    }

    // ---- internals ----

    private IEnumerable<int> GetIndexes(T item)
    {
        int h1 = item?.GetHashCode() ?? 0;
        int h2 = HashCode.Combine(h1, 0x9e3779b9);

        for (int i = 0; i < _hashCount; i++)
        {
            // Double-hashing: g(i) = h1 + i*h2
            int combined = HashCode.Combine(h1, i * h2);
            // Map to [0, _bitCount)
            yield return (int)((uint)combined % (uint)_bitCount);
        }
    }
}
