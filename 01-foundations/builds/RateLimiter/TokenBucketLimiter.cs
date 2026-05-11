namespace RateLimiter;

/// <summary>
/// Token Bucket rate limiter.
///
/// Tokens accumulate at <see cref="_refillRate"/> tokens/second up to
/// <see cref="_capacity"/>.  Each <see cref="TryConsume"/> call removes one
/// token; the call fails immediately (no blocking) if the bucket is empty.
/// </summary>
public sealed class TokenBucketLimiter
{
    private readonly double _capacity;
    private readonly double _refillRate; // tokens per second
    private double _tokens;
    private DateTime _lastRefill;
    private readonly object _lock = new();

    /// <param name="capacity">Maximum tokens the bucket can hold.</param>
    /// <param name="refillRatePerSecond">Tokens added per second.</param>
    public TokenBucketLimiter(double capacity, double refillRatePerSecond)
    {
        _capacity = capacity;
        _refillRate = refillRatePerSecond;
        _tokens = capacity;          // Start full
        _lastRefill = DateTime.UtcNow;
    }

    /// <summary>
    /// Attempts to consume one token.
    /// Returns <c>true</c> if the request is allowed; <c>false</c> if throttled.
    /// </summary>
    public bool TryConsume()
    {
        lock (_lock)
        {
            Refill();
            if (_tokens >= 1.0)
            {
                _tokens -= 1.0;
                return true;
            }
            return false;
        }
    }

    /// <summary>Current token count (snapshot, for diagnostics).</summary>
    public double AvailableTokens
    {
        get { lock (_lock) { Refill(); return _tokens; } }
    }

    private void Refill()
    {
        var now = DateTime.UtcNow;
        double elapsed = (now - _lastRefill).TotalSeconds;
        _tokens = Math.Min(_capacity, _tokens + elapsed * _refillRate);
        _lastRefill = now;
    }
}
