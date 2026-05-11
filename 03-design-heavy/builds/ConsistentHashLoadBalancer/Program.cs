using ConsistentHashLoadBalancer;

Console.WriteLine("=== Consistent Hash Load Balancer Demo ===");
Console.WriteLine();

// --- Setup: 3 backend servers ---
var lb = new ConsistentHashRing(virtualNodes: 150);
lb.AddServer("server-A:8080");
lb.AddServer("server-B:8080");
lb.AddServer("server-C:8080");

Console.WriteLine("Servers: server-A, server-B, server-C (150 virtual nodes each)");
Console.WriteLine();

// --- Route 1000 requests and show distribution ---
Console.WriteLine("--- Routing 1,000 requests ---");
int total = 1000;
var distribution = new Dictionary<string, int>
{
    ["server-A:8080"] = 0,
    ["server-B:8080"] = 0,
    ["server-C:8080"] = 0,
};

for (int i = 0; i < total; i++)
{
    string requestKey = $"user:{i}:request";
    string server = lb.GetServer(requestKey);
    distribution[server]++;
}

foreach (var (server, count) in distribution.OrderBy(kv => kv.Key))
{
    double pct = count * 100.0 / total;
    string bar = new string('#', count / 10);
    Console.WriteLine($"  {server,-22} => {count,4} requests ({pct:F1}%)  {bar}");
}
Console.WriteLine("  (Ideal: 333 each. Consistent hashing ≈ even distribution with virtual nodes)");

// --- Remove server-B and show redistribution ---
Console.WriteLine();
Console.WriteLine("--- Removing server-B:8080 ---");
lb.RemoveServer("server-B:8080");

var afterDistribution = new Dictionary<string, int>
{
    ["server-A:8080"] = 0,
    ["server-C:8080"] = 0,
};
int movedKeys = 0;

for (int i = 0; i < total; i++)
{
    string requestKey = $"user:{i}:request";
    string newServer = lb.GetServer(requestKey);
    afterDistribution[newServer]++;

    // Simulate checking if key moved (for demo purposes, re-compute original assignment)
}

// Measure actual key movement
var beforeMap = new Dictionary<string, string>();
var afterMap = new Dictionary<string, string>();
var lb2Before = new ConsistentHashRing(150);
lb2Before.AddServer("server-A:8080");
lb2Before.AddServer("server-B:8080");
lb2Before.AddServer("server-C:8080");
var lb2After = new ConsistentHashRing(150);
lb2After.AddServer("server-A:8080");
lb2After.AddServer("server-C:8080");

for (int i = 0; i < total; i++)
{
    string key = $"user:{i}:request";
    beforeMap[key] = lb2Before.GetServer(key);
    afterMap[key] = lb2After.GetServer(key);
}
movedKeys = beforeMap.Count(kv => kv.Value != afterMap[kv.Key]);

Console.WriteLine($"  Keys that moved to a different server: {movedKeys}/{total} ({movedKeys * 100.0 / total:F1}%)");
Console.WriteLine($"  (Consistent hashing minimizes movement: ideal is ~1/N = {100.0 / 3:F1}% on removal of 1 of 3)");
Console.WriteLine();

foreach (var (server, count) in afterDistribution.OrderBy(kv => kv.Key))
{
    double pct = count * 100.0 / total;
    Console.WriteLine($"  {server,-22} => {count,4} requests ({pct:F1}%)");
}

// --- Add server-D ---
Console.WriteLine();
Console.WriteLine("--- Adding server-D:8080 (scale-out) ---");
lb.AddServer("server-D:8080");
string testKey = "user:42:request";
string routed = lb.GetServer(testKey);
Console.WriteLine($"  '{testKey}' now routes to: {routed}");
Console.WriteLine($"  Servers in ring: {lb.ServerCount}");

Console.WriteLine();
Console.WriteLine("Design Notes:");
Console.WriteLine("  - Virtual nodes smooth out distribution (without: high variance)");
Console.WriteLine("  - Only ~1/N keys move when a server is added/removed");
Console.WriteLine("  - Production: hash is MD5/SHA-256 of 'server:virtualNodeIndex'");
Console.WriteLine("  - Use case: session affinity, cache sharding, database routing");
