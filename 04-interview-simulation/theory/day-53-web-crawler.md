# Day 53 — Web Crawler (Deep Dive)

## Key Concepts
- Politeness policy: respect robots.txt, rate-limit per domain
- URL frontier: priority queue (freshness + PageRank score) + seen-URL dedup (Bloom filter)
- Distributed crawl coordinator: consistent hashing assigns domains to workers
- Content extraction: parse HTML, extract links, detect duplicates (SimHash)
- Rendering: headless Chrome for JS-heavy pages (expensive, use sparingly)

## Architecture Notes
```
Seed URLs → URL Frontier (Priority Queue)
                    ↓
              Scheduler (consistent hash by domain)
                    ↓
         Crawler Workers (fetch, parse, extract)
              ↓              ↓
       Content Store    Link Extractor
         (S3/HDFS)           ↓
                       URL Dedup (Bloom Filter)
                             ↓
                       URL Frontier (re-enqueue)
```
- robots.txt: cache per domain, TTL 24h; honour Crawl-delay directive
- Politeness: token bucket per domain (e.g. 1 req/sec per domain)
- SimHash: detect near-duplicate content (Hamming distance < 3 = duplicate)

## Trade-offs

| Approach A — BFS frontier | Approach B — Priority queue frontier |
|---|---|
| Simple FIFO ordering | Crawl high-value pages first |
| May crawl low-value pages | Requires freshness + rank scoring |
| Good for full coverage | Good for focused/news crawlers |
| Prefer for archival crawls | Prefer for search engine crawlers |

## RANCS Walkthrough
- **R** — Crawl the web, discover and index pages, respect politeness, handle 1B pages/month
- **A** — Seed → Frontier → Scheduler → Workers → Content Store + Link Extractor → Frontier
- **N** — 1B pages/month = 400 pages/sec; avg 100KB/page → 40 MB/sec bandwidth
- **C** — URL Frontier, Bloom Filter (dedup), Crawl Workers, robots.txt Cache, SimHash, S3
- **S** — Partition domains across workers via consistent hashing; 400 workers for 1 page/worker/sec

## Mistakes to Avoid
- No deduplication → infinite crawl loops (A→B→A)
- Ignoring robots.txt → legal/ethical issues + IP bans
- Crawling JS pages with simple HTTP fetch → empty content
- No prioritisation → waste budget on low-value pages
- Not handling crawler traps (calendars, infinite pagination)

## Reflection
> Cross-reference Day 35 (Web Crawler) and Day 42 (Google Search). The crawler is the "C" in the search pipeline. Knowing where it fits in the larger system earns you bonus points.
