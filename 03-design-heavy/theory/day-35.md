# Day 35 — Designing a Web Crawler (Google Bot / Common Crawl)

> **TLDR**
> A web crawler is a distributed system that discovers, downloads, and indexes web pages at
> planetary scale. Core challenges: politeness (don't hammer servers), deduplication (avoid
> re-crawling the same URL billions of times), prioritisation (crawl high-value pages first),
> and handling modern JS-heavy pages. Think BFS with a priority queue, Bloom filter for seen
> URLs, and a distributed coordinator to partition the web across workers.

---

## Key Concepts

### High-Level Architecture

```
                        ┌──────────────────────────────────────────┐
                        │           Crawl Coordinator               │
                        │  (URL Frontier + Priority Queue)          │
                        └───────────────┬──────────────────────────┘
                                        │ assign URL batches
              ┌─────────────────────────▼─────────────────────────┐
              │                  Fetcher Fleet                     │
              │  Fetcher-1   Fetcher-2  ...  Fetcher-N             │
              │  (HTTP/HTTPS + headless Chrome for JS pages)       │
              └────┬──────────────┬──────────────────┬────────────┘
                   │              │                  │
          ┌────────▼──┐   ┌───────▼────┐   ┌────────▼──────┐
          │  robots.txt│   │  HTML Parse│   │  Link Extractor│
          │  checker   │   │  + store   │   │  + normalise  │
          └────────────┘   └────────────┘   └───────┬───────┘
                                                     │ new URLs
                                         ┌───────────▼───────────┐
                                         │  URL Dedup Service     │
                                         │  (Bloom Filter + DB)   │
                                         └───────────┬───────────┘
                                                     │ unseen URLs
                                         ┌───────────▼───────────┐
                                         │  URL Frontier (Redis   │
                                         │  sorted set / Kafka)   │
                                         └───────────────────────┘
```

### Seed URLs
- Start with a curated list of high-authority domains (Wikipedia, .gov, .edu, major news)
- Bootstrapped from prior crawl snapshots (Common Crawl publishes WARC files)
- DMOZ / Open Directory was the historic seed source

### BFS vs Priority Queue
| Strategy | How it works | Best for |
|---|---|---|
| Pure BFS | FIFO queue, crawl level by level | Small focused crawls |
| Priority queue | Score URLs by PageRank estimate, freshness, domain authority | Large-scale web crawl |
| DFS | Follow links depth-first | Rare; risk of getting stuck in deep link traps |

**Prioritisation signals:**
- PageRank estimate (from previous crawl)
- Domain authority score
- Sitemap priority hint (`<priority>` in sitemap.xml)
- Refresh rate hint (`<changefreq>`)
- Last-modified header delta

### Politeness Policy
Never hammer a single host. Two rules:
1. **Per-host delay**: wait ≥ `Crawl-delay` from robots.txt (default 1 s if absent)
2. **Per-host queue**: one outstanding request per host at a time

```
Per-host state in Redis:
  key: "host:last_fetch:www.example.com"
  value: epoch_ms
  
Before fetch:
  elapsed = now - last_fetch[host]
  if elapsed < crawl_delay[host]:
      re-enqueue with delay
```

### robots.txt
Fetchers must respect `robots.txt` before crawling any URL on a host.

```
# Example robots.txt
User-agent: Googlebot
Disallow: /private/
Crawl-delay: 2

User-agent: *
Disallow: /admin/
Allow: /
```

**Implementation note:** Cache `robots.txt` per host with a TTL of 24 h. Parse once; check every URL.

### URL Deduplication — Bloom Filter

A Bloom filter lets you check "have I seen this URL before?" with O(1) time and sub-byte
memory per URL, at the cost of a configurable false-positive rate (typically 0.1%).

```
Parameters for 10 billion URLs at 0.1% false-positive rate:
  m (bits) ≈ -n × ln(p) / (ln 2)² ≈ 143 GB  (in-memory: use Redis BitSet or distributed Bloom)
  k (hash functions) ≈ 7

False positive: crawl the same URL twice (acceptable)
False negative: impossible (we never miss a new URL)
```

**Practical approach:** Two-tier dedup
1. In-memory Bloom filter per crawler node (fast, local)
2. Centralised Redis Bloom filter (`BF.ADD` / `BF.EXISTS`) across the fleet
3. Persistent URL-seen table in Cassandra for exact-match backup and re-crawl scheduling

### Distributed Crawl Coordinator
Partition the URL space across N fetcher pods using consistent hashing on the host name so
all URLs for the same host go to the same worker (preserving politeness queues).

```
worker = hash(hostname) % N

Coordinator responsibilities:
  - Accept extracted URLs from fetchers
  - Dedup check
  - Score / prioritise
  - Route to the correct fetcher shard
  - Track crawl budget per domain
```

**Kafka topology:**
```
Fetcher → "extracted-urls" topic (partitioned by hash(hostname))
          → Dedup consumer group
          → "frontier" topic (partitioned by hash(hostname))
          → Fetcher consumer group (same partition = same fetcher)
```

### Link Extraction and URL Normalisation
After downloading HTML, a parser extracts all `<a href>`, `<link>`, `<script src>`, etc.

**Normalisation rules:**
- Lowercase scheme and host
- Remove default ports (`:80`, `:443`)
- Resolve relative URLs against base
- Remove fragment (`#section`) — same page
- Canonicalise query params (sort alphabetically)
- Strip session IDs (`?sid=abc`, `?PHPSESSID=...`)

### Rendering JavaScript Pages (Headless Chrome)
~30% of the modern web requires JavaScript execution to expose links or content.

```
Strategy A — Fast path (static HTML):
  HTTP GET → parse HTML → extract links

Strategy B — JS rendering path:
  Puppeteer / Playwright headless Chrome → wait for networkidle → extract DOM → parse

Decision heuristic:
  if response has <noscript> or SPA shell (<div id="root"></div>):
      enqueue for JS rendering queue
  else:
      fast-path parse
```

**Cost:** JS rendering is 50-200× more expensive than plain HTTP fetch. Limit to ~5% of crawl
volume unless running a focused JS-heavy crawler.

### Crawl Budget
Google allocates a finite crawl budget per domain per day. Factors:
- Host server capacity (respect `Crawl-delay`)
- Page quality / PageRank
- Site freshness (news sites get larger budgets)
- Robots.txt crawl rate limit

```
Budget enforcement:
  max_pages_per_domain_per_day = f(domain_authority, server_response_time)
  Track pages_fetched[domain] in Redis with daily TTL
  if pages_fetched[domain] >= budget:
      skip until next day
```

### Storage
| Component | Storage | Why |
|---|---|---|
| Raw HTML/WARC | S3 / GCS | Cheap, durable, re-processable |
| Parsed text | Elasticsearch / Solr | Full-text search |
| URL frontier | Redis sorted set | Low-latency priority queue |
| URL seen set | Redis Bloom + Cassandra | Fast dedup, durable backup |
| Crawl metadata | PostgreSQL / Cassandra | Crawl history, re-crawl schedule |

### Re-Crawl Scheduling
```
For each crawled page, estimate next crawl time:
  if page changed since last crawl:
      decrease interval (crawl more often)
  else:
      increase interval (crawl less often)

Exponential back-off on unchanged pages up to max_interval (e.g. 30 days)
```

---

## .NET 8 Code Snippet — Politeness Scheduler

```csharp
// Politeness queue using Redis sorted set
// Score = earliest_allowed_fetch_time (Unix ms)
public class PolitenessScheduler(IDatabase redis)
{
    private const string FrontierKey = "url:frontier";
    private const int DefaultDelayMs = 1_000;

    public async Task EnqueueAsync(string url, string host, int crawlDelayMs = DefaultDelayMs)
    {
        double fetchAt = DateTimeOffset.UtcNow
                            .AddMilliseconds(crawlDelayMs)
                            .ToUnixTimeMilliseconds();
        // ZADD frontier <score> <url>  — sorted by earliest fetch time
        await redis.SortedSetAddAsync(FrontierKey, url, fetchAt);
    }

    public async Task<string?> DequeueReadyAsync()
    {
        double now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        // ZRANGEBYSCORE frontier -inf <now> LIMIT 0 1
        var entries = await redis.SortedSetRangeByScoreWithScoresAsync(
            FrontierKey, stop: now, take: 1);

        if (entries.Length == 0) return null;

        string url = entries[0].Element!;
        await redis.SortedSetRemoveAsync(FrontierKey, url);
        return url;
    }
}
```

---

## .NET 8 Code Snippet — Bloom Filter Dedup (StackExchange.Redis)

```csharp
// Requires RedisBloom module: BF.ADD / BF.EXISTS
public class BloomUrlDedup(IDatabase redis)
{
    private const string BloomKey = "bloom:seen-urls";

    public async Task<bool> IsSeenAsync(string normalizedUrl)
    {
        // Returns 1 if probably seen, 0 if definitely not seen
        var result = await redis.ExecuteAsync("BF.EXISTS", BloomKey, normalizedUrl);
        return (int)result == 1;
    }

    public async Task MarkSeenAsync(string normalizedUrl)
    {
        await redis.ExecuteAsync("BF.ADD", BloomKey, normalizedUrl);
    }
}
```

---

## Key Trade-offs

| Decision | Option A | Option B | Recommendation |
|---|---|---|---|
| URL frontier storage | Redis sorted set | Kafka topic | Redis for low-latency priority ops; Kafka for throughput at massive scale |
| Dedup | Bloom filter only | Bloom + exact DB | Bloom for speed; exact DB for recovery after restart |
| JS rendering | Always headless Chrome | Only on demand | On-demand (heuristic); headless is 50-200× costlier |
| Host partitioning | Consistent hash | Random | Consistent hash; preserves politeness queues per host |
| Crawl frequency | Fixed interval | Adaptive | Adaptive; saves budget on static pages |
| Storage format | Raw HTML | WARC | WARC (includes HTTP headers, metadata); reprocessable |

---

## Interview Checklist

- [ ] Start with seed URLs and explain how the graph exploration works (BFS + priority queue)
- [ ] Always mention politeness: per-host delay, one-request-at-a-time per host
- [ ] Explain robots.txt parsing and caching (24h TTL per host)
- [ ] Describe Bloom filter for URL dedup: false positives OK, false negatives impossible
- [ ] Mention consistent hashing on hostname to route all URLs for a host to the same fetcher
- [ ] Explain crawl budget: domain authority × server speed → pages/day cap
- [ ] Describe the JS rendering decision: heuristic detection → headless Chrome pool
- [ ] Cover URL normalisation: lowercase, remove fragments, canonical query params
- [ ] Mention WARC format for raw storage and re-processing capability
- [ ] Discuss adaptive re-crawl scheduling (increase interval on unchanged pages)
- [ ] Address scale numbers: Google crawls ~15 billion pages/day; requires O(1000) fetcher pods
- [ ] Mention distributed coordinator (Kafka partitioned by hostname) for coordination at scale

---

## Cross-References

- **Day 31** — Kafka as the URL frontier message bus; stream processing for link extraction
- **Day 32** — Consistent hashing to shard the fetcher fleet
- **Day 33** — Multi-tenancy concepts apply to per-domain isolation in crawl scheduling
- **Day 34** — Rate limiting (token bucket) per host = politeness enforcement pattern
- **Day 42** — Web crawler feeds the inverted index; this day is the "crawl" pillar of search
