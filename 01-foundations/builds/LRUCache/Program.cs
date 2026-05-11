using LRUCache;

Console.WriteLine("=============================================================");
Console.WriteLine("  LRU CACHE  —  Capacity-5 Eviction Demo");
Console.WriteLine("=============================================================\n");

var cache = new LruCache<string, string>(capacity: 5);

// ── Helper ────────────────────────────────────────────────────────────────────
void Put(string key, string value)
{
    var evicted = cache.Put(key, value);
    string evictedMsg = evicted is not null ? $"  ← evicted '{evicted}'" : "";
    Console.WriteLine($"  PUT  {key,-10} = {value,-15}{evictedMsg}");
    PrintOrder();
}

void Get(string key)
{
    bool hit = cache.TryGet(key, out var val);
    string result = hit ? $"'{val}'" : "MISS";
    Console.WriteLine($"  GET  {key,-10} → {result}");
    if (hit) PrintOrder();
}

void PrintOrder()
{
    var keys = cache.GetKeysLruToMru();
    Console.WriteLine($"          Order (LRU→MRU): [{string.Join(", ", keys)}]  size={cache.Count}/{cache.Capacity}");
}

// ── Demo ──────────────────────────────────────────────────────────────────────
Console.WriteLine("[ Step 1 ]  Fill cache to capacity:\n");
Put("A", "Apple");
Put("B", "Banana");
Put("C", "Cherry");
Put("D", "Date");
Put("E", "Elderberry");

Console.WriteLine("\n[ Step 2 ]  Access 'A' and 'C' to make them recently used:\n");
Get("A");
Get("C");

Console.WriteLine("\n[ Step 3 ]  Insert 'F' — should evict LRU 'B':\n");
Put("F", "Fig");

Console.WriteLine("\n[ Step 4 ]  Insert 'G' — should evict LRU 'D':\n");
Put("G", "Grape");

Console.WriteLine("\n[ Step 5 ]  Attempt to get evicted key 'B':\n");
Get("B");

Console.WriteLine("\n[ Step 6 ]  Update existing key 'A' — no eviction:\n");
Put("A", "Avocado");

Console.WriteLine("\n[ Step 7 ]  Insert 'H' — evicts LRU 'E':\n");
Put("H", "Honeydew");

Console.WriteLine("\n[ Step 8 ]  Final cache state:\n");
var final = cache.GetKeysLruToMru();
Console.WriteLine($"  Keys (LRU→MRU): [{string.Join(", ", final)}]");
foreach (var k in final)
{
    cache.TryGet(k, out var v);
    Console.WriteLine($"    {k} = {v}");
}

Console.WriteLine("\n=============================================================");
Console.WriteLine("  LRU evicts the least recently *used* item — not inserted.");
Console.WriteLine("=============================================================");
