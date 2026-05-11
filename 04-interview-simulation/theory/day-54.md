# Day 54 — Mock Design: Content Delivery Network (CDN)

> **TLDR**
> Designing a CDN is a distributed systems and networking problem that spans PoP placement strategy, cache hierarchy, routing, purge propagation, and edge compute. The hard parts are anycast routing, cache invalidation consistency, and the long-tail content problem. This mock is common in infrastructure and platform engineering interviews.

---

## 45-Minute Mock Walkthrough

### Phase R — Requirements (Minutes 0–7)

**Clarifying questions and answers:**

| Question | Answer |
|----------|--------|
| Content types? | Static assets (JS/CSS/images), video chunks, API responses |
| Global scale? | 200 PoPs across 6 continents; 1 Tbps peak egress |
| Cache control? | Honour origin Cache-Control headers; support manual purge |
| Edge compute? | Yes — lightweight JS/Wasm at edge (like Cloudflare Workers) |
| DDoS mitigation? | Yes — Layer 3/4 and Layer 7 protection at edge |
| Origin model? | Origin pull (lazy caching) for most content; push for critical assets |
| Video? | Chunked video (HLS/DASH) — cache at chunk granularity |
| Long-tail content? | Cold assets still need to be served; acceptable with higher latency |

**Requirement table:**

```
┌──────────────────────────────────────────────────────────────────────┐
│ REQUIREMENT TABLE — CDN Design                                       │
├─────────────────────┬────────────────────────────────────────────────┤
│ Functional          │                                                │
│  Cache and serve    │ Static assets, video chunks, API responses     │
│  Origin pull        │ On cache miss, fetch from origin + cache       │
│  Cache purge        │ Invalidate by URL, tag, or prefix              │
│  Edge compute       │ Run lightweight functions at PoP               │
│  DDoS mitigation    │ Rate limiting, IP blocking at edge             │
├─────────────────────┼────────────────────────────────────────────────┤
│ Non-Functional      │                                                │
│  Latency            │ P99 < 50ms from edge to user                   │
│  Throughput         │ 1 Tbps peak egress                             │
│  Cache hit ratio    │ Target > 90% hit ratio                         │
│  Purge propagation  │ Stale content evicted from all PoPs in < 60s   │
│  Availability       │ 99.999% — CDN must survive origin outage       │
├─────────────────────┼────────────────────────────────────────────────┤
│ Out of Scope        │ Origin server infrastructure, billing, analytics│
└─────────────────────┴────────────────────────────────────────────────┘
```

---

### Phase A — Architecture (Minutes 7–17)

```
End User
  │
  │ DNS lookup: cdn.example.com → Anycast IP
  │
  ▼
┌─────────────────────────────────────────────────────────────┐
│                      PoP (Point of Presence)                │
│                                                             │
│  ┌────────────┐    ┌────────────────┐   ┌───────────────┐  │
│  │  Anycast   │    │  Edge Cache    │   │  Edge Compute │  │
│  │  Router    │───►│  (L1 Cache)    │   │  (JS/Wasm)    │  │
│  │            │    │  100 TB SSD    │   │               │  │
│  └────────────┘    └───────┬────────┘   └───────────────┘  │
│                            │ MISS                           │
│                            ▼                               │
│                   ┌────────────────┐                        │
│                   │  Shield PoP    │ ← Regional aggregator  │
│                   │  (L2 Cache)    │   reduces origin load  │
│                   └───────┬────────┘                        │
└───────────────────────────┼─────────────────────────────────┘
                            │ MISS (< 10% of requests)
                            ▼
                   ┌────────────────┐
                   │  Origin Server │ ← Customer's infrastructure
                   └────────────────┘
                            │
                   ┌────────▼───────┐
                   │  Purge Control │ ← Propagates invalidation
                   │  Plane         │   to all PoPs
                   └────────────────┘
```

**Two-tier cache hierarchy:**
- **L1 (Edge PoP):** 100 TB SSD per PoP; serves end users with < 10ms local delivery.
- **L2 (Shield PoP):** 1 PB per regional hub; aggregates cache misses from multiple edge PoPs before hitting origin.

With two tiers, a cache miss in edge PoP hits the shield PoP (not origin) ~80% of the time, reducing origin load by ~10×.

---

### Phase N — Capacity Estimates (Minutes 17–22)

```
Egress bandwidth:
  1 Tbps peak = 1,000 Gbps / 200 PoPs = 5 Gbps per PoP average
  (distribution is non-uniform — major US/EU PoPs handle 20× more)

Cache storage:
  90% cache hit ratio target
  1 Tbps egress × 90% from cache = 900 Gbps served from edge
  Average object size: 100 KB (mix of assets + video chunks)
  Objects served/s: 1 Tbps / (100 KB × 8) ≈ 1.25M objects/s globally

Cache sizing per PoP:
  Working set (top 80% of traffic) at 90% hit: each PoP needs to hold
  ~10M unique objects × 100 KB = 1 TB hot working set per PoP
  100 TB SSD provides 100× working set capacity — very comfortable

Purge propagation:
  200 PoPs, propagation via pub/sub control plane
  Purge message size: ~100 bytes
  1,000 purge events/s × 200 PoPs × 100 bytes = 20 MB/s control plane traffic
  → Small, handled by a dedicated Kafka cluster

Cache hit ratio math:
  Miss rate = 1 - hit rate = 10%
  Origin QPS = 1.25M × 10% = 125K origin requests/s
  With shield PoP absorbing 80% of misses: origin QPS = 25K req/s (manageable)
```

---

### Phase C — Component Deep Dives (Minutes 22–38)

#### Deep Dive 1: Anycast Routing

Anycast assigns the same IP address to multiple PoP servers. The BGP routing protocol routes packets to the topographically nearest PoP.

```
User in London queries cdn.example.com:
  DNS returns 1.2.3.4 (anycast IP, same for all PoPs)
  BGP router in London ISP sends packets to nearest PoP announcing 1.2.3.4
  → London PoP serves request (< 20ms)

User in Sydney queries cdn.example.com:
  Same IP (1.2.3.4)
  BGP routes to Sydney PoP (not London)
  → Sydney PoP serves request (< 20ms)

Failover: if London PoP goes down, BGP withdraws its announcement of 1.2.3.4.
  → Traffic reroutes to Amsterdam PoP (next nearest)
  → Automatic, no DNS TTL delay
```

**Why not GeoDNS?**
GeoDNS routes based on DNS query origin — but resolvers can be geographically distant from clients. Anycast routes on actual packet path, which is more accurate.

---

#### Deep Dive 2: Cache-Control Headers and Origin Pull

```
Origin sends:
  Cache-Control: public, max-age=86400, s-maxage=3600, stale-while-revalidate=60

CDN interpretation:
  max-age=86400       → browser caches for 24h
  s-maxage=3600       → CDN caches for 1h (overrides max-age for shared caches)
  stale-while-revalidate=60 → serve stale content for 60s while fetching fresh

Origin pull flow (on cache MISS):
  1. Edge PoP misses → checks Shield PoP
  2. Shield PoP misses → fetches from origin
  3. Shield caches response per s-maxage directive
  4. Shield returns to Edge; Edge also caches
  5. Subsequent requests within s-maxage window are served from cache

Vary header handling:
  Cache-Control: public, max-age=3600
  Vary: Accept-Encoding
  → CDN maintains separate cache entries for gzip vs br vs identity encodings
```

---

#### Deep Dive 3: Purge Propagation

```
Customer initiates purge via API:
  POST /purge
  Body: { "urls": ["https://cdn.example.com/assets/app.js"],
          "tags": ["release-v1.2.3"] }

Purge control plane:
  1. Validate customer auth + rate limit (100 purge reqs/day per customer)
  2. Write purge event to Kafka topic "cache.purge" with:
     { purge_id, customer_id, urls[], tags[], issued_at }
  3. 200 PoP agents consume from "cache.purge" topic (consumer group per PoP)
  4. Each agent deletes matching cache entries from local SSD
  5. Agent reports completion: { purge_id, pop_id, completed_at }
  6. Purge API marks purge as complete when all 200 PoPs report

Target propagation time: < 60s (SLA)
Monitoring: alert if any PoP takes > 45s (gives 15s buffer)
```

---

#### Deep Dive 4: Video Chunk Caching

HLS (HTTP Live Streaming) and DASH split video into segments (chunks):

```
Video manifest: /video/abc123/index.m3u8      (small, changes rarely)
Video chunks:   /video/abc123/seg001.ts       (2-4 seconds, ~1 MB each)
                /video/abc123/seg002.ts
                ...

Cache strategy:
  Manifest: Cache-Control: max-age=5 (refreshes for live stream)
            Cache-Control: max-age=3600 (stable for VOD)
  Chunks:   Cache-Control: public, max-age=31536000, immutable
            → Chunks never change (content-addressed by segment timestamp)
            → Cache indefinitely; evict only by LRU

Byte-range requests:
  Some clients request partial chunks (Range: bytes=0-524287)
  CDN must handle range requests from cached full chunks
  → Store full chunk; slice on delivery

Chunk pre-warming:
  For popular upcoming live events, pre-push first N chunks to all PoPs
  before stream start → eliminates first-chunk cache miss storm
```

---

#### Deep Dive 5: DDoS Mitigation at Edge

| Attack type | L3/L4 mitigation | L7 mitigation |
|-------------|-----------------|---------------|
| UDP flood | Anycast absorbs; rate limit per source IP | N/A |
| SYN flood | SYN cookies at edge router | N/A |
| HTTP flood (volumetric) | N/A | Rate limit: 1K req/s per IP |
| Slowloris | N/A | Connection timeout: 10s for headers |
| Cache-busting (unique URLs) | N/A | Normalise query string; WAF rule |
| Amplification (DNS/NTP) | Block outbound on UDP 53/123 | N/A |

**Cache-busting attack:** attacker appends random query strings to bypass cache.
Mitigation: CDN strips or normalises query strings (configurable per customer rule).

```
Incoming: /image.png?cachebuster=83729482
Normalised cache key: /image.png  ← query string stripped
→ Cache hit ratio unaffected
```

---

#### Deep Dive 6: Cache Hit Ratio Math

```
Hit ratio target: 90%
Miss ratio: 10%

Factors that reduce hit ratio:
  1. Low TTL (max-age=0 or no-cache) → 0% hit ratio for those objects
  2. Personalised responses (Set-Cookie or Vary: Authorization) → not cacheable
  3. Long-tail content (millions of unique URLs, each accessed rarely)
  4. Cache invalidation purges before TTL expiry

Improving hit ratio:
  1. Increase s-maxage on static assets (max-age=31536000 for immutable assets)
  2. Normalise cache keys (strip tracking params)
  3. Implement stale-while-revalidate for slightly stale content
  4. Use surrogate keys (cache tags) for granular purge vs full purge

For the long tail:
  Top 10% of URLs generate 90% of traffic (Pareto)
  Long tail gets served from shield PoP or origin — accept higher latency
  For truly cold content: async warm from origin into shield PoP on first access
```

---

### Phase S — Scaling Discussion (Minutes 38–43)

| Bottleneck | Resolution |
|-----------|-----------|
| Single PoP overloaded | BGP traffic engineering; add PoP in same metro |
| Origin overload | Shield PoP aggregation; stale-while-revalidate |
| Purge propagation slow | Dedicated Kafka cluster for control plane; SLA monitoring |
| Edge compute execution time | 10ms CPU budget per function; isolate per tenant |
| SSD cache capacity | Tiered SSD → HDD → cold object store (S3 Glacier) |

---

## Debrief + Scoring Rubric

| Dimension | Strong Hire | Hire | No Hire |
|-----------|------------|------|---------|
| Anycast routing | BGP, same IP, nearest PoP, failover mechanism | "Anycast routes to nearest" | GeoDNS only |
| Cache hierarchy | Two-tier (edge + shield); explains origin offload benefit | Two tiers mentioned | Single cache layer |
| Cache-Control | Interprets s-maxage, stale-while-revalidate, Vary | Cache-Control headers mentioned | TTL only |
| Purge propagation | Kafka fan-out, < 60s SLA, monitoring | "Propagate to all PoPs" | No purge design |
| DDoS mitigation | L3/L4 + L7 techniques, cache-busting prevention | One technique | Not addressed |
| Hit ratio math | Pareto, TTL optimisation, surrogate keys | Hit ratio mentioned | Not discussed |

---

## Cross-References

- Day 1: Latency constants — propagation delay drives PoP placement strategy.
- Day 43: RANCS — apply for the full 45-min structure.
- Day 45: Estimation — bandwidth and cache storage sizing.
- Day 46: High-level design — CDN is the "CDN/queue" box in the 5-component skeleton.
- Day 48: Trade-off articulation — origin pull vs push, two-tier vs single-tier.

---

## Interview Checklist

- [ ] Explain anycast routing: same IP, BGP routes to nearest PoP, automatic failover.
- [ ] Design a two-tier cache hierarchy (edge PoP + shield PoP) and explain the origin offload benefit.
- [ ] Interpret Cache-Control headers: s-maxage, stale-while-revalidate, Vary.
- [ ] Design purge propagation via Kafka fan-out with a < 60s SLA.
- [ ] Address the long-tail content problem and accept higher latency for cold assets.
- [ ] Describe video chunk caching: immutable chunks with very long TTLs.
- [ ] Explain at least two DDoS mitigation techniques at the edge.
- [ ] Define cache hit ratio math and name three techniques to improve it.
- [ ] Explain why normalising query strings protects against cache-busting attacks.
- [ ] Mention edge compute (Cloudflare Workers pattern) for lightweight request processing.
