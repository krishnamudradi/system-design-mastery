namespace RateLimiter;

/// <summary>
/// Sliding Window rate limiter.
///
/// Maintains a <see cref="Queue{T}"/> of request timestamps.  On each call,
/// it removes timestamps older than the window, then accepts the request only
/// if the queue size is below the configured limit.
/// </summary>
public sealed class SlidingWindowLimiter
{
    private readonly int _maxRequests;
    private readonly TimeSpan _window;
    private readonly Queue<DateTime> _timestamps = new();
    private readonly object _lock = new();

    /// <param name="maxRequests">Maximum requests allowed inside <paramref name="window"/>.</param>
    /// <param name="window">Rolling time window.</param>
    public SlidingWindowLimiter(int maxRequests, TimeSpan window)
    {
        _maxRequests = maxRequests;
        _window = window;
    }

    /// <summary>
    /// Returns <c>true</c> if the request is within the allowed rate;
    /// <c>false</c> if the caller should be throttled.
    /// </summary>
    public bool IsAllowed()
    {
        lock (_lock)
        {
            var now = DateTime.UtcNow;
            var cutoff = now - _window;

            // Evict timestamps outside the window
            while (_timestamps.Count > 0 && _timestamps.Peek() <= cutoff)
                _timestamps.Dequeue();

            if (_timestamps.Count < _maxRequests)
            {
                _timestamps.Enqueue(now);
                return true;
            }
            return false;
        }
    }

    /// <summary>Number of requests currently tracked in the window.</summary>
    public int CurrentCount
    {
        get
        {
            lock (_lock)
            {
                var cutoff = DateTime.UtcNow - _window;
                // Peek without dequeuing for a clean count
                return _timestamps.Count(t => t > cutoff);
            }
        }
    }
}
