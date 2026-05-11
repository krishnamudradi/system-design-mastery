using System.Security.Cryptography;
using System.Text;

namespace ConsistentHashing;

/// <summary>
/// Consistent hash ring using virtual nodes.
/// Each physical node is replicated <see cref="VirtualNodesPerNode"/> times
/// around a 0-2^32 ring so that key distribution stays balanced even when
/// nodes are added or removed.
/// </summary>
public sealed class HashRing
{
    private readonly SortedDictionary<uint, string> _ring = new();
    private readonly HashSet<string> _nodes = new();
    private readonly int _virtualNodesPerNode;

    public int VirtualNodesPerNode => _virtualNodesPerNode;
    public IReadOnlySet<string> Nodes => _nodes;

    public HashRing(int virtualNodesPerNode = 150)
    {
        _virtualNodesPerNode = virtualNodesPerNode;
    }

    /// <summary>Adds a physical node and its virtual replicas to the ring.</summary>
    public void AddNode(string node)
    {
        if (!_nodes.Add(node))
            throw new InvalidOperationException($"Node '{node}' is already in the ring.");

        for (int i = 0; i < _virtualNodesPerNode; i++)
        {
            uint hash = ComputeHash($"{node}:{i}");
            // Silently skip on collision (astronomically rare with uint space)
            _ring.TryAdd(hash, node);
        }
    }

    /// <summary>Removes a physical node and all of its virtual replicas.</summary>
    public void RemoveNode(string node)
    {
        if (!_nodes.Remove(node))
            throw new InvalidOperationException($"Node '{node}' is not in the ring.");

        for (int i = 0; i < _virtualNodesPerNode; i++)
        {
            uint hash = ComputeHash($"{node}:{i}");
            _ring.Remove(hash);
        }
    }

    /// <summary>
    /// Returns the node responsible for the given key.
    /// Walks clockwise from the key's position; wraps to the first node.
    /// </summary>
    public string GetNode(string key)
    {
        if (_ring.Count == 0)
            throw new InvalidOperationException("The ring is empty. Add at least one node.");

        uint hash = ComputeHash(key);

        // Find first virtual node with hash >= key's hash
        foreach (var kvp in _ring)
        {
            if (kvp.Key >= hash)
                return kvp.Value;
        }

        // Wrap around: the key falls after the last virtual node
        return _ring.Values.First();
    }

    /// <summary>Returns a snapshot of the key distribution across all nodes.</summary>
    public Dictionary<string, int> GetDistribution(IEnumerable<string> keys)
    {
        var dist = _nodes.ToDictionary(n => n, _ => 0);
        foreach (var key in keys)
        {
            var node = GetNode(key);
            dist[node]++;
        }
        return dist;
    }

    // ---- helpers ----

    private static uint ComputeHash(string input)
    {
        byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        // Use first 4 bytes as a uint
        return BitConverter.ToUInt32(bytes, 0);
    }
}
