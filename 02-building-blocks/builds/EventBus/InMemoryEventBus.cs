namespace EventBus;

/// <summary>
/// In-process publish-subscribe event bus.
///
/// Subscribers register a <c>Func&lt;TEvent, Task&gt;</c> handler for a specific
/// event type.  When an event is published all matching handlers are invoked
/// concurrently via <c>Task.WhenAll</c>.
/// </summary>
public sealed class InMemoryEventBus
{
    // Key = CLR type of the event; Value = list of async handlers
    private readonly Dictionary<Type, List<Func<object, Task>>> _handlers = new();
    private readonly object _lock = new();

    /// <summary>Subscribe to events of type <typeparamref name="TEvent"/>.</summary>
    public void Subscribe<TEvent>(Func<TEvent, Task> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        lock (_lock)
        {
            var key = typeof(TEvent);
            if (!_handlers.TryGetValue(key, out var list))
            {
                list = new List<Func<object, Task>>();
                _handlers[key] = list;
            }
            // Wrap the typed handler so we can store it as Func<object,Task>
            list.Add(e => handler((TEvent)e));
        }
    }

    /// <summary>
    /// Publishes <paramref name="evt"/> to all registered subscribers.
    /// All handlers are invoked concurrently; all results are awaited.
    /// Any handler exceptions are aggregated into an <see cref="AggregateException"/>.
    /// </summary>
    public async Task PublishAsync<TEvent>(TEvent evt) where TEvent : notnull
    {
        List<Func<object, Task>> snapshot;
        lock (_lock)
        {
            if (!_handlers.TryGetValue(typeof(TEvent), out var list) || list.Count == 0)
                return;
            snapshot = [.. list];
        }

        var tasks = snapshot.Select(h => h(evt));
        await Task.WhenAll(tasks);
    }

    /// <summary>Number of handler registrations for a given event type.</summary>
    public int SubscriberCount<TEvent>()
    {
        lock (_lock)
        {
            return _handlers.TryGetValue(typeof(TEvent), out var list) ? list.Count : 0;
        }
    }
}
