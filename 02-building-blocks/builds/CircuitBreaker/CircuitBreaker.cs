namespace CircuitBreaker;

public enum CircuitState { Closed, Open, HalfOpen }

/// <summary>
/// Circuit Breaker pattern implementation.
///
/// State machine:
///   Closed   → failures reach threshold                  → Open
///   Open     → timeout elapsed                           → HalfOpen
///   HalfOpen → single probe succeeds                     → Closed
///   HalfOpen → single probe fails                        → Open (reset timer)
///
/// All calls in the Open state are short-circuited and throw
/// <see cref="CircuitBreakerOpenException"/> immediately.
/// </summary>
public sealed class CircuitBreaker<TException> where TException : Exception
{
    private readonly int _failureThreshold;
    private readonly TimeSpan _openTimeout;

    private CircuitState _state = CircuitState.Closed;
    private int _failureCount;
    private DateTime _openedAt;
    private readonly object _lock = new();

    public CircuitState State => _state;
    public int FailureCount => _failureCount;

    public event Action<CircuitState, CircuitState>? StateChanged;

    /// <param name="failureThreshold">Consecutive failures before opening.</param>
    /// <param name="openTimeout">How long to stay Open before probing again.</param>
    public CircuitBreaker(int failureThreshold = 3, TimeSpan? openTimeout = null)
    {
        _failureThreshold = failureThreshold;
        _openTimeout = openTimeout ?? TimeSpan.FromSeconds(5);
    }

    /// <summary>
    /// Executes <paramref name="action"/> through the circuit breaker.
    /// Throws <see cref="CircuitBreakerOpenException"/> if the circuit is Open.
    /// </summary>
    public async Task<T> ExecuteAsync<T>(Func<Task<T>> action)
    {
        lock (_lock)
        {
            if (_state == CircuitState.Open)
            {
                if (DateTime.UtcNow - _openedAt >= _openTimeout)
                    Transition(CircuitState.HalfOpen);
                else
                    throw new CircuitBreakerOpenException("Circuit is Open — request short-circuited.");
            }
        }

        try
        {
            var result = await action();
            OnSuccess();
            return result;
        }
        catch (TException ex)
        {
            OnFailure(ex);
            throw;
        }
    }

    /// <summary>Overload for void-like Task.</summary>
    public Task ExecuteAsync(Func<Task> action) =>
        ExecuteAsync(async () => { await action(); return true; });

    // ── helpers ───────────────────────────────────────────────────────────────

    private void OnSuccess()
    {
        lock (_lock)
        {
            _failureCount = 0;
            if (_state == CircuitState.HalfOpen)
                Transition(CircuitState.Closed);
        }
    }

    private void OnFailure(Exception _)
    {
        lock (_lock)
        {
            _failureCount++;
            if (_state == CircuitState.HalfOpen || _failureCount >= _failureThreshold)
            {
                _openedAt = DateTime.UtcNow;
                Transition(CircuitState.Open);
            }
        }
    }

    private void Transition(CircuitState next)
    {
        var prev = _state;
        _state = next;
        if (prev != next)
            StateChanged?.Invoke(prev, next);
    }
}

/// <summary>Thrown when a call is rejected because the circuit is Open.</summary>
public sealed class CircuitBreakerOpenException(string message) : Exception(message);
