# Day 11 — Caching & CDN

## Key Concepts

### Cache Hierarchy (Layers)

```
L1: In-process cache (microseconds, ~100MB, per-instance)
L2: Distributed cache — Redis/Memcached (< 1ms, GBs, shared)
L3: Database query cache (10s ms)
L4: CDN edge cache (varies, global, petabytes)
```

### Where to Cache

| Location | What to Cache | Lifetime |
|----------|--------------|---------|
| **Client** | Static assets, API responses | Minutes to days |
| **CDN** | Images, JS, CSS, video segments | Days to weeks |
| **API Gateway** | GET responses | Seconds to minutes |
| **Application** | User sessions, feature flags | Seconds to hours |
| **Database** | Query result cache (risky) | Seconds |

### CDN (Content Delivery Network)
Global network of edge servers that cache content close to users.

**How CDN works:**
1. User requests `cdn.example.com/image.jpg`
2. DNS routes to nearest CDN edge PoP (Point of Presence)
3. Cache HIT → serve from edge (< 10ms)
4. Cache MISS → fetch from origin, cache at edge, serve user

**CDN for dynamic content (Edge Computing):**
- Cloudflare Workers: Run JS at the edge (< 1ms startup)
- AWS Lambda@Edge: Run Lambda at CloudFront edges
- Cache partial dynamic responses (e.g., user-agnostic parts)

**CDN origin pull vs push:**
- **Pull**: CDN fetches from origin on first request (lazy) — easier, less control
- **Push**: You pre-populate CDN (for known large files, events)

### Cache Invalidation
*"There are only two hard things in computer science: cache invalidation and naming things."*

**Strategies:**
1. **TTL-based**: Item expires after N seconds (simplest)
2. **Event-driven invalidation**: Write path invalidates cache entry
3. **Cache versioning**: `cache_key = resource_id + version`
4. **Surrogate keys (cache tags)**: Tag entries; invalidate by tag

## Trade-offs

| Decision | Pros | Cons |
|----------|------|------|
| Short TTL | Fresh data | More cache misses, DB load |
| Long TTL | Fewer misses, less DB load | Stale data |
| Write-through | Always fresh | Write latency |
| Cache-aside | Only cache hot data | Miss latency on first access |
| CDN push | Pre-warm for events | Manual management |
| CDN pull | Zero ops | Origin load on cold start |

## Real-World Examples

- **Netflix**: Uses CDN for video (100% hit rate for popular content). Open Connect Appliances (OCAs) deployed in ISPs
- **Facebook**: Memcache (TAO) at massive scale — billions of QPS
- **Cloudflare**: Cache HIT ratio > 85% for most zones. Saves terabytes of origin bandwidth

## FAANG Interview Tips

- CDN is the first answer to "how do you reduce latency globally for static content"
- Cache warming strategy: don't let cache go cold in production — use pre-warming scripts
- Thundering herd on cache expiry: use stale-while-revalidate or probabilistic early expiry
- Mention that caching can mask DB issues — always have circuit breakers for cache failures

## Practice Questions

1. How does a CDN work? Explain the request flow for a cache miss.
2. You need to invalidate a cached user profile across 200 CDN edge nodes immediately. How?
3. Design a caching strategy for a social media news feed. What do you cache and for how long?
4. Explain the thundering herd problem and three ways to mitigate it.
5. A feature flag service must serve flags in < 1ms to 50 microservices. How do you architect this?
