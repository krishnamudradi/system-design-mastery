namespace ConsistentHashLoadBalancer;

using System.Security.Cryptography;
using System.Text;

/// <summary>
/// Consistent Hash Ring with virtual nodes.
///
/// How it works:
///   1. For each server, create N virtual nodes distributed around a 0-2^32 ring.
///   2. To route a request: hash the key, walk clockwise on the ring to the first virtual node.
///   3. Adding/removing a server only affects the ~1/N fraction of keys near that server.
///
/// Why virtual nodes?
///   Without them, if servers have different positions, distribution is uneven.
///   With 150 virtual nodes, distribution variance is typically within ±5%.
/// </summary>
public sealed class ConsistentHashRing
{
    private readonly SortedDictionary<uint, string> _ring = new();
    private readonly HashSet<string> _servers = new();
    private readonly int _virtualNodes;
    private readonly object _lock = new();

    public ConsistentHashRing(int virtualNodes = 150)
    {
        if (virtualNodes < 1)
            throw new ArgumentOutOfRangeException(nameof(virtualNodes), "Must have at least 1 virtual node.");
        _virtualNodes = virtualNodes;
    }

    public int ServerCount { get { lock (_lock) { return _servers.Count; } } }
    public int RingSize { get { lock (_lock) { return _ring.Count; } } }

    /// <summary>Add a server to the ring with <see cref="_virtualNodes"/> virtual nodes.</summary>
    public void AddServer(string server)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(server);
        lock (_lock)
        {
            if (!_servers.Add(server))
                return; // Already present

            for (int i = 0; i < _virtualNodes; i++)
            {
                uint hash = Hash($"{server}:vn{i}");
                // Handle rare hash collision: shift by 1 until slot is free
                while (_ring.ContainsKey(hash)) hash++;
                _ring[hash] = server;
            }
        }
    }

    /// <summary>Remove a server and all its virtual nodes from the ring.</summary>
    public void RemoveServer(string server)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(server);
        lock (_lock)
        {
            if (!_servers.Remove(server))
                return;

            var toRemove = _ring.Where(kv => kv.Value == server).Select(kv => kv.Key).ToList();
            foreach (var key in toRemove)
                _ring.Remove(key);
        }
    }

    /// <summary>
    /// Route a request key to the nearest server clockwise on the ring.
    /// Returns null if the ring is empty.
    /// </summary>
    public string GetServer(string requestKey)
    {
        if (string.IsNullOrEmpty(requestKey))
            throw new ArgumentException("Request key cannot be null or empty.", nameof(requestKey));

        lock (_lock)
        {
            if (_ring.Count == 0)
                throw new InvalidOperationException("No servers in the ring.");

            uint hash = Hash(requestKey);

            // Find the first virtual node >= hash (clockwise walk)
            foreach (var (position, server) in _ring)
            {
                if (position >= hash)
                    return server;
            }

            // Wrap around: return the first node on the ring
            return _ring.Values.First();
        }
    }

    /// <summary>
    /// Compute a 32-bit hash of a string using MD5.
    /// MD5 is used here for its uniform distribution; collision-resistance is not required.
    /// </summary>
    private static uint Hash(string input)
    {
        byte[] bytes = MD5.HashData(Encoding.UTF8.GetBytes(input));
        return BitConverter.ToUInt32(bytes, 0);
    }
}
