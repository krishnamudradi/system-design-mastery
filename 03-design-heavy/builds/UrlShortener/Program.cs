using UrlShortener;

Console.WriteLine("=== URL Shortener Demo ===");
Console.WriteLine();

var shortener = new UrlShortenerService(codeLength: 7);

string[] urls =
[
    "https://www.example.com/very/long/path/to/some/article?utm_source=newsletter&utm_campaign=2026",
    "https://github.com/dotnet/runtime/blob/main/src/libraries/System.Collections/README.md",
    "https://docs.microsoft.com/en-us/dotnet/core/whats-new/dotnet-8/overview",
    "https://stackoverflow.com/questions/1234567/how-does-consistent-hashing-work-in-distributed-systems",
    "https://www.youtube.com/watch?v=dQw4w9WgXcQ"
];

Console.WriteLine("--- Shortening URLs ---");
var codes = new List<string>();
foreach (var url in urls)
{
    string code = shortener.Shorten(url);
    codes.Add(code);
    Console.WriteLine($"  {url[..Math.Min(60, url.Length)]}...");
    Console.WriteLine($"  => https://short.ly/{code}");
    Console.WriteLine();
}

Console.WriteLine("--- Resolving Codes ---");
foreach (var code in codes)
{
    string? resolved = shortener.Resolve(code);
    Console.WriteLine($"  https://short.ly/{code} => {resolved?[..Math.Min(60, resolved?.Length ?? 0)] ?? "NOT FOUND"}");
}

Console.WriteLine();
Console.WriteLine("--- Collision Test: 10,000 unique URLs ---");
var bulkShortener = new UrlShortenerService(codeLength: 6);
int total = 10_000;
var generatedCodes = new HashSet<string>();
int collisions = 0;
for (int i = 0; i < total; i++)
{
    string testUrl = $"https://example.com/page/{i}/details?v={i * 31}";
    string code = bulkShortener.Shorten(testUrl);
    if (!generatedCodes.Add(code))
        collisions++;
}
Console.WriteLine($"  Total shortened: {total:N0}");
Console.WriteLine($"  Unique codes:    {generatedCodes.Count:N0}");
Console.WriteLine($"  Collisions:      {collisions} (expected: 0 — auto-increment IDs are unique)");

Console.WriteLine();
Console.WriteLine("--- Invalid Resolve ---");
Console.WriteLine($"  Resolve('XXXXXXX') => {shortener.Resolve("XXXXXXX") ?? "null (not found)"}");

Console.WriteLine();
Console.WriteLine("--- Base62 Encoder Roundtrip ---");
ulong[] testValues = [0UL, 1UL, 61UL, 62UL, 3_521_614_606_207UL]; // 3.5T = 7-char max in base62
foreach (var v in testValues)
{
    string encoded = Base62Encoder.Encode(v);
    ulong decoded = Base62Encoder.Decode(encoded);
    Console.WriteLine($"  {v,20} => '{encoded}' => {decoded} (roundtrip ok: {v == decoded})");
}

Console.WriteLine();
Console.WriteLine("Design Notes:");
Console.WriteLine("  - Base62 of auto-increment ID guarantees no collisions");
Console.WriteLine("  - 7-char base62 supports up to 62^7 = 3.5 trillion URLs");
Console.WriteLine("  - In production: ID generator is distributed (Snowflake / DB sequence)");
Console.WriteLine("  - Custom aliases: store in same map with alias as key");
Console.WriteLine("  - Analytics: wrap Resolve() with async click tracking via Kafka");
