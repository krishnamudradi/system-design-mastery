namespace LRUCache;

/// <summary>
/// Thread-safe Least-Recently-Used cache with O(1) Get and Put.
///
/// Implementation: a doubly-linked list keeps access order; a dictionary
/// maps keys to list nodes for O(1) lookup.  The tail is the MRU item;
/// the head is the LRU candidate evicted when capacity is exceeded.
/// </summary>
public sealed class LruCache<TKey, TValue> where TKey : notnull
{
    private readonly int _capacity;
    private readonly Dictionary<TKey, LinkedListNode<(TKey Key, TValue Value)>> _map;
    private readonly LinkedList<(TKey Key, TValue Value)> _list;
    private readonly object _lock = new();

    public int Count => _map.Count;
    public int Capacity => _capacity;

    public LruCache(int capacity)
    {
        if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
        _capacity = capacity;
        _map = new Dictionary<TKey, LinkedListNode<(TKey, TValue)>>(capacity + 1);
        _list = new LinkedList<(TKey, TValue)>();
    }

    /// <summary>
    /// Retrieves a value by key.  Moves the entry to MRU position.
    /// Returns <c>default</c> and <c>false</c> on cache miss.
    /// </summary>
    public bool TryGet(TKey key, out TValue? value)
    {
        lock (_lock)
        {
            if (_map.TryGetValue(key, out var node))
            {
                // Move to tail (most-recently used)
                _list.Remove(node);
                _list.AddLast(node);
                value = node.Value.Value;
                return true;
            }
            value = default;
            return false;
        }
    }

    /// <summary>
    /// Inserts or updates a key-value pair.
    /// If capacity is exceeded the least-recently-used entry is evicted.
    /// Returns the evicted key (if any).
    /// </summary>
    public TKey? Put(TKey key, TValue value)
    {
        lock (_lock)
        {
            TKey? evicted = default;

            if (_map.TryGetValue(key, out var existing))
            {
                // Update in place and move to tail
                _list.Remove(existing);
                existing = _list.AddLast((key, value));
                _map[key] = existing;
                return evicted;
            }

            // New entry — evict LRU head if full
            if (_map.Count >= _capacity)
            {
                var lruNode = _list.First!;
                evicted = lruNode.Value.Key;
                _list.RemoveFirst();
                _map.Remove(evicted!);
            }

            var newNode = _list.AddLast((key, value));
            _map[key] = newNode;
            return evicted;
        }
    }

    /// <summary>Returns keys from LRU (index 0) to MRU (last index).</summary>
    public IReadOnlyList<TKey> GetKeysLruToMru()
    {
        lock (_lock)
        {
            return _list.Select(e => e.Key).ToList();
        }
    }
}
