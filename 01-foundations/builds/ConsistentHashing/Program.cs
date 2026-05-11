using ConsistentHashing;

Console.WriteLine("=============================================================");
Console.WriteLine("  CONSISTENT HASHING  —  Virtual Node Ring Demo");
Console.WriteLine("=============================================================\n");

// ── 1. Build initial ring with 3 nodes ────────────────────────────────────────
var ring = new HashRing(virtualNodesPerNode: 150);
string[] initialNodes = ["NodeA", "NodeB", "NodeC"];

Console.WriteLine("[ Step 1 ]  Adding 3 nodes to the ring …");
foreach (var n in initialNodes)
{
    ring.AddNode(n);
    Console.WriteLine($"  + {n}  (150 virtual nodes placed)");
}

// ── 2. Sample key set ─────────────────────────────────────────────────────────
var sampleKeys = Enumerable.Range(1, 20)
    .Select(i => $"key:{i:D3}")
    .ToList();

Console.WriteLine("\n[ Step 2 ]  Key → Node assignments (initial):\n");
Console.WriteLine($"  {"Key",-12}  {"Node",-10}");
Console.WriteLine($"  {new string('-', 12)}  {new string('-', 10)}");
foreach (var key in sampleKeys)
    Console.WriteLine($"  {key,-12}  {ring.GetNode(key),-10}");

// ── 3. Distribution before change ─────────────────────────────────────────────
var allKeys = Enumerable.Range(1, 10_000).Select(i => $"key:{i}").ToList();
var dist3 = ring.GetDistribution(allKeys);

Console.WriteLine("\n[ Step 3 ]  Distribution across 10 000 keys (3 nodes):\n");
PrintDistribution(dist3, allKeys.Count);

// ── 4. Add a 4th node and observe key remapping ───────────────────────────────
Console.WriteLine("\n[ Step 4 ]  Adding NodeD …");
ring.AddNode("NodeD");

var dist4 = ring.GetDistribution(allKeys);
Console.WriteLine("\n  Distribution across 10 000 keys (4 nodes):\n");
PrintDistribution(dist4, allKeys.Count);

// ── 5. Remove a node ──────────────────────────────────────────────────────────
Console.WriteLine("\n[ Step 5 ]  Removing NodeB …");
ring.RemoveNode("NodeB");

var dist3b = ring.GetDistribution(allKeys);
Console.WriteLine("\n  Distribution across 10 000 keys (NodeA, NodeC, NodeD):\n");
PrintDistribution(dist3b, allKeys.Count);

// ── 6. Reassignment report ────────────────────────────────────────────────────
Console.WriteLine("\n[ Step 6 ]  Sample key routing after removal:\n");
Console.WriteLine($"  {"Key",-12}  {"Node",-10}");
Console.WriteLine($"  {new string('-', 12)}  {new string('-', 10)}");
foreach (var key in sampleKeys)
    Console.WriteLine($"  {key,-12}  {ring.GetNode(key),-10}");

Console.WriteLine("\n=============================================================");
Console.WriteLine("  Done. Consistent hashing minimises remapping on changes.");
Console.WriteLine("=============================================================");

// ── helper ────────────────────────────────────────────────────────────────────
static void PrintDistribution(Dictionary<string, int> dist, int total)
{
    Console.WriteLine($"  {"Node",-12}  {"Keys",6}  {"Share",8}  Bar");
    Console.WriteLine($"  {new string('-', 12)}  {new string('-', 6)}  {new string('-', 8)}  {new string('-', 20)}");
    foreach (var (node, count) in dist.OrderBy(kv => kv.Key))
    {
        double pct = (double)count / total * 100;
        string bar = new string('#', (int)(pct / 2));
        Console.WriteLine($"  {node,-12}  {count,6}  {pct,7:F2}%  {bar}");
    }
}
