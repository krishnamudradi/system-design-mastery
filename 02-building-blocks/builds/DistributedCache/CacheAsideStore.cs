using Microsoft.Extensions.Caching.Memory;

namespace DistributedCache;

/// <summary>
/// Cache-Aside pattern wrapper around <see cref="IMemoryCache"/>.
///
/// On a cache miss the store calls the supplied <paramref name="dbLoader"/>
/// delegate, stores the result with the given TTL, and returns the value.
/// On a cache hit the delegate is never invoked.
///
/// Statistics (hits, misses, evictions) are tracked for demo purposes.
/// </summary>
public sealed class CacheAsideStore : IDisposable
{
    private readonly IMemoryCache _cache;
    private int _hits;
    private int _misses;
    private int _evictions;

    public int Hits => _hits;
    public int Misses => _misses;
    public int Evictions => _evictions;

    public CacheAsideStore(IMemoryCache cache)
    {
        _cache = cache;
    }

    /// <summary>
    /// Gets the value for <paramref name="key"/> from cache.
    /// On a miss, <paramref name="dbLoader"/> is awaited and the result is
    /// cached for <paramref name="ttl"/>.
    /// </summary>
    public async Task<T?> GetOrSetAsync<T>(
        string key,
        Func<Task<T?>> dbLoader,
        TimeSpan ttl)
    {
        if (_cache.TryGetValue(key, out T? cached))
        {
            Interlocked.Increment(ref _hits);
            return cached;
        }

        Interlocked.Increment(ref _misses);

        // Load from simulated DB
        var value = await dbLoader();

        if (value is not null)
        {
            var options = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(ttl)
                .RegisterPostEvictionCallback((k, _, reason, _) =>
                {
                    if (reason != EvictionReason.Replaced)
                        Interlocked.Increment(ref _evictions);
                });

            _cache.Set(key, value, options);
        }

        return value;
    }

    /// <summary>Explicitly removes an entry (e.g. after a write/update).</summary>
    public void Invalidate(string key) => _cache.Remove(key);

    public void Dispose() => _cache.Dispose();
}
