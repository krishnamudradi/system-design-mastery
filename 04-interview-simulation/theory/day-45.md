# Day 45 — Back-of-Envelope Estimation Practice

> **TLDR**
> Estimation is not about precision — it is about demonstrating that your design decisions are grounded in data. Master the three templates (QPS, storage, bandwidth), learn the 30-second technique, and memorise the dozen constants that appear in every FAANG interview. Practice with URL shortener, WhatsApp, and YouTube until it is automatic.

---

## Key Concepts

### Why Estimation Matters in an Interview

Back-of-envelope estimation signals:
1. You understand real-world scale.
2. Your architecture choices are data-driven, not arbitrary.
3. You can detect when a naive design will not fit the numbers.

An interviewer who hears "let's put everything in a single Postgres instance" needs to see the numbers that prove (or disprove) that this is viable. Without estimates, all architectural claims are unverifiable opinions.

---

### Constants to Memorise

These 14 numbers appear in virtually every estimation problem.

| Constant | Value | Interview application |
|---------|-------|----------------------|
| L1 cache access | 1 ns | CPU-bound hot-path analysis |
| L2 cache access | 4 ns | Same |
| Main RAM read | 100 ns | Memory access in tight loops |
| SSD random read | 16 μs | DB index lookup cost |
| HDD random seek | 10 ms | Why HDDs cannot serve OLTP |
| Network same-DC | 0.5 ms | Intra-cluster RPC budget |
| Network cross-DC | 500 ms | Why active-active multi-region is hard |
| Internet (US coast-to-coast) | 150 ms | Client-server round trip |
| 1 GB RAM | 1 GB = 10⁹ bytes | Memory sizing |
| SSD sequential read | 500 MB/s | Batch read throughput |
| Network bandwidth (1 GbE) | 125 MB/s | Per-host ingress cap |
| Character (UTF-8 ASCII) | 1 byte | Text sizing |
| Average photo (compressed) | 300 KB | Image storage sizing |
| Average video (HD, 1 min) | 50 MB | Video storage sizing |

**Memory trick:** L1 (1ns) → RAM (100ns, ×100) → SSD (16μs, ×160) → HDD (10ms, ×600) → network.

---

### The 30-Second Estimation Technique

A structured approach to any estimation question:

```
1. Anchor on DAU          (given or assumed)
2. Derive requests/day    (DAU × actions per user per day)
3. Convert to QPS         (requests/day ÷ 86,400)
4. Size peak QPS          (QPS × 2–3× for peak factor)
5. Estimate storage/day   (writes/day × average object size)
6. Project 5-year storage (storage/day × 365 × 5)
7. Estimate bandwidth     (peak write QPS × average payload size)
```

Always state your assumptions out loud. "I'm assuming 10% of DAU are active at peak hour, which gives me a 10× peak multiplier."

---

### Template 1 — DAU/MAU to QPS

```
Given:    100M DAU
Assume:   Each user performs 5 reads and 1 write per day

Reads/day  = 100M × 5   = 500M  reads/day
Writes/day = 100M × 1   = 100M writes/day

Average read  QPS = 500M  / 86,400 ≈  5,800 QPS
Average write QPS = 100M  / 86,400 ≈  1,160 QPS

Peak factor = 3× (traffic spikes during business hours)
Peak read  QPS ≈ 17,400 QPS
Peak write QPS ≈  3,480 QPS

Rule of thumb: for a 2× margin, provision for 35K read QPS and 7K write QPS.
```

---

### Template 2 — Storage Sizing

```
Given:    1,160 write QPS (from above)
Payload:  Average tweet = 280 chars ≈ 300 bytes
          Metadata (user_id, timestamp, likes) ≈ 200 bytes
          Total per record ≈ 500 bytes

Storage/day  = 100M writes × 500 bytes = 50 GB/day
Storage/year = 50 GB × 365            ≈ 18 TB/year
Storage/5yr  = 18 TB × 5              ≈ 90 TB

Media attachments (assume 20% of tweets have a 300 KB image):
Image storage/day = 100M × 0.20 × 300 KB = 6 TB/day
Image storage/5yr = 6 TB × 365 × 5      ≈ 10.9 PB

→ Media requires object storage (S3/GCS), not relational DB.
```

---

### Template 3 — Bandwidth

```
Given:    Peak read QPS = 17,400
Payload:  Average response body = 1 KB (tweet + metadata)

Read bandwidth  = 17,400 QPS × 1 KB  ≈ 17 MB/s  ≈  136 Mbps
Write bandwidth = 3,480 QPS × 500 B  ≈  1.7 MB/s ≈   14 Mbps

Media read bandwidth (assume 5% of reads return a 300 KB image):
Media BW = 17,400 × 0.05 × 300 KB   ≈ 261 MB/s  ≈ 2.1 Gbps

→ At 2.1 Gbps, a single 10 GbE host can serve media.
→ But with CDN caching, origin bandwidth drops by ~90%.
→ Net origin bandwidth: ~210 MB/s — manageable on 4 hosts.
```

---

### Template 4 — Memory Footprint (Cache Sizing)

```
Hot data assumption: 20% of content receives 80% of traffic (Pareto).
Total stored content: 90 TB (5-year tweet store)

Hot data = 90 TB × 0.20 = 18 TB
→ Too large for a single Redis instance (max ~100 GB practical).

Strategy: cache only the last 24 hours of tweets per user's feed.
Active feed cache: DAU × avg feed size × tweet size
= 100M × 500 tweets × 300 bytes = 15 TB

Distributed Redis cluster with 256 GB nodes:
Nodes needed = 15 TB / 256 GB ≈ 60 nodes (with replication: 120 nodes)
```

---

### Worked Example 1 — URL Shortener

**Assumptions:**
- 100M URLs shortened per day (write-heavy relative to a news site, but read-heavy overall).
- 10:1 read-to-write ratio → 1B redirects/day.

```
Write QPS = 100M / 86,400 ≈ 1,160 writes/s
Read  QPS = 1B   / 86,400 ≈ 11,600 reads/s  (peak: ~35K reads/s)

Storage per URL record:
  short_code  (7 bytes) + long_url (200 bytes avg) + metadata (100 bytes) = 307 bytes ≈ 300 bytes

Storage/day  = 100M × 300 B   = 30 GB/day
Storage/5yr  = 30 GB × 1,825  ≈ 55 TB (well within object store limits)

Cache sizing (20% hot):
Hot URLs = 55 TB × 0.20 = 11 TB — too much for a single cache.
BUT: 80% of traffic hits the top 1M URLs.
Top 1M cache: 1M × 300 B = 300 MB → fits in a single Redis instance.

Conclusion: Simple Redis cache for top URLs; persistent store for long tail.
```

---

### Worked Example 2 — WhatsApp

**Assumptions:**
- 2B users, 50% DAU = 1B DAU.
- Each user sends 40 messages/day.

```
Messages/day = 1B × 40 = 40B messages/day
Write QPS    = 40B / 86,400 ≈ 463,000 msg/s (peak: ~1.4M/s)

Message size = 100 bytes (text) + 50 bytes metadata = 150 bytes
Storage/day  = 40B × 150 B = 6 TB/day
Storage/year = 6 TB × 365 = 2.2 PB/year

Media (assume 10% of messages are 300 KB images):
Media/day    = 40B × 0.10 × 300 KB = 1.2 PB/day  ← this is the real cost

Connections:
Each active user holds a persistent WebSocket connection.
1B DAU × peak 30% online simultaneously = 300M concurrent connections.
→ Standard TCP servers handle ~65K connections/port.
→ Need dedicated connection management (Erlang/Elixir or Netty-style NIO).
```

---

### Worked Example 3 — YouTube

**Assumptions:**
- 2B MAU, 500M DAU.
- Upload: 500 hours of video uploaded per minute.
- View: each user watches 60 min/day.

```
Upload rate   = 500 hr/min × 60 min/hr × 60 s/min = 1,800,000 s video/min
Upload BW (1080p ≈ 2 Mbps): 1,800,000 s × 2 Mbps = 3.6 Tbps ingress

Views/day = 500M × 60 min × 60 s = 1.8 × 10¹² seconds watched/day
At 2 Mbps average: egress = 1.8T s × 2 Mbps = 3.6 × 10¹⁸ bits/day
= 3.6 Pbits/day ÷ 8 = 450 PB/day egress

Storage/day (raw, before transcoding):
500 hr/min × 60 min × 1,440 min/day × 2 Mbps / 8 = 10.8 PB/day

After transcoding to 5 resolutions (×2.5 overhead): ≈ 27 PB/day

→ YouTube requires multi-region object storage, CDN at Tbps scale,
  and aggressive deduplication to manage storage costs.
```

---

## C# Context — Estimation as Code

Encoding estimates in a quick .NET script during a take-home or pairing session demonstrates rigour:

```csharp
static class CapacityEstimator
{
    const long SecondsPerDay = 86_400;

    public static void EstimateUrlShortener()
    {
        long dau              = 100_000_000;
        double writesPerUser  = 1.0;
        double readsPerWrite  = 10.0;

        long writesPerDay = (long)(dau * writesPerUser);
        long readsPerDay  = (long)(writesPerDay * readsPerWrite);

        double avgWriteQps = (double)writesPerDay / SecondsPerDay;
        double avgReadQps  = (double)readsPerDay  / SecondsPerDay;
        double peakReadQps = avgReadQps * 3;       // 3× peak factor

        int recordSizeBytes = 307;
        long storagePerDay  = writesPerDay * recordSizeBytes;
        long storage5Yr     = storagePerDay * 365L * 5;

        Console.WriteLine($"Avg write QPS : {avgWriteQps:N0}");
        Console.WriteLine($"Avg read  QPS : {avgReadQps:N0}");
        Console.WriteLine($"Peak read QPS : {peakReadQps:N0}");
        Console.WriteLine($"Storage/day   : {storagePerDay / 1e9:F1} GB");
        Console.WriteLine($"Storage/5yr   : {storage5Yr   / 1e12:F1} TB");
    }
}
```

---

## Trade-offs

| Estimation choice | Pros | Cons |
|-------------------|------|------|
| Optimistic (low) numbers | Simpler design | Under-provisioned in production |
| Pessimistic (high) numbers | Safe headroom | Over-engineered, expensive |
| Pareto-based cache sizing | Realistic | Requires understanding of access patterns |
| Uniform cache sizing | Simple | Wastes memory on cold data |

---

## Cross-References

- Day 1: Latency constants — the table is reproduced here in expanded form.
- Day 43: RANCS framework — estimation is Phase N.
- Day 44: Requirements clarification — DAU/MAU gathered here feed all templates.
- Day 46: High-level design — estimates validate your architectural choices.

---

## Practice Questions

1. Estimate QPS, storage, and bandwidth for an Instagram-like service (100M DAU, 50M photos/day).
2. How many servers are needed to handle 500K concurrent WebSocket connections?
3. Estimate the CDN egress cost if YouTube serves 450 PB/day at $0.02/GB.
4. A URL shortener receives 10K new URLs/day. Will a single PostgreSQL instance be sufficient for 5 years?
5. How many Redis nodes (256 GB each) are needed to cache 1 year of hot tweet data?

---

## Interview Checklist

- [ ] State your DAU assumption explicitly before starting any calculation.
- [ ] Derive QPS from DAU × actions/day ÷ 86,400 — never guess QPS directly.
- [ ] Apply a 2–3× peak factor on top of average QPS.
- [ ] Estimate both text/metadata storage and media storage separately.
- [ ] Project storage 5 years forward to check if the design scales.
- [ ] Compute bandwidth to check if single-host limits are exceeded.
- [ ] Use Pareto (80/20) to size the cache — never cache everything.
- [ ] State the 14 constants from memory when needed — no phone allowed.
- [ ] Conclude each estimate with a design implication ("this means we need sharding").
- [ ] Round liberally — 463K rounds to 500K; say "roughly half a million."
