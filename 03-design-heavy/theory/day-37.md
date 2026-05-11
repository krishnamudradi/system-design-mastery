# Day 37 — Designing YouTube / Netflix (Video Streaming Platform)

> **TLDR**
> A video platform must handle two deeply asymmetric workloads: a heavy, latency-tolerant
> **write pipeline** (upload → transcode → store), and an ultra-low-latency, massive-scale
> **read path** (stream to millions of concurrent viewers via CDN edge nodes). The key
> architectural bets are: a transcoding DAG for multi-resolution output, adaptive bitrate
> (HLS/DASH) for variable network conditions, CDN edge caching for popular content, and
> hot/cold tiering to manage storage cost.

---

## Key Concepts

### High-Level Architecture

```
  UPLOAD PATH                             STREAM PATH
  ──────────                             ────────────
  Creator                                Viewer
    │                                      │
    ▼                                      ▼
  Chunked Upload API                    CDN Edge (PoP)
  (resumable, TUS protocol)              │  cache hit? ──► serve HLS chunk
    │                                    │  miss?
    ▼                                    ▼
  Raw Video S3 Bucket              Origin Server (S3)
    │                                    ▲
    ▼                                    │
  Transcoding Orchestrator ────────────►S3 (processed segments)
  (DAG: FFmpeg workers)
    │ emit events
    ▼
  Metadata DB (Postgres/Cassandra)
  Search Index (Elasticsearch)
  Recommendation Engine
```

### Video Upload Pipeline

#### Chunked / Resumable Upload
Large video files (multi-GB) must survive network interruptions.

```
Client splits file into 5–10 MB chunks.
  POST /upload/init  → returns upload_id
  PUT  /upload/{upload_id}/chunk/{n} → idempotent, retry-safe
  POST /upload/{upload_id}/complete  → triggers transcoding

Server-side: reassemble chunks in S3 using S3 Multipart Upload API.
```

#### Transcoding DAG

```
Raw Video
  │
  ├── Audio extraction   → AAC 128kbps
  ├── Thumbnail generation → 3 thumbnails at t=10%, 50%, 90%
  ├── Transcode 2160p/4K  → H.265, 12 Mbps
  ├── Transcode 1080p     → H.264, 4  Mbps
  ├── Transcode 720p      → H.264, 2  Mbps
  ├── Transcode 480p      → H.264, 1  Mbps
  └── Transcode 360p      → H.264, 500 Kbps
  
  Each output → segmented into 2-second HLS chunks (.ts files)
  Manifest (.m3u8) written to S3
```

**Orchestration:** AWS Step Functions / Apache Airflow / custom DAG on Kafka tasks.
Each transcode task is idempotent and can be retried independently.

### Adaptive Bitrate Streaming — HLS / DASH

| Protocol | Full name | Segment format | Manifest |
|---|---|---|---|
| HLS | HTTP Live Streaming (Apple) | .ts / .fmp4 | .m3u8 |
| DASH | Dynamic Adaptive Streaming (MPEG) | .mp4 segments | .mpd |

**Client ABR algorithm:**
```
Player monitors:
  - Download throughput of last N segments
  - Buffer fill level (seconds of video buffered)
  
If throughput < bitrate_current × safety_factor:
    switch down to lower rendition
If throughput > bitrate_next × safety_factor AND buffer > threshold:
    switch up to higher rendition
```

YouTube uses QUIC/HTTP3 for reduced head-of-line blocking and faster ramp-up.

### CDN Edge Caching

```
Popularity distribution follows Zipf's law:
  Top 0.1% of videos account for ~50% of views

Hot content: cached at all CDN PoPs (200+ globally)
Warm content: cached at regional CDN nodes (20–30 regions)
Cold content: served from origin S3 (long-tail 99%)
```

**Cache key:** `{cdn_pop}/{video_id}/{resolution}/{segment_number}.ts`

**Cache-Control headers:**
- HLS segments: `Cache-Control: public, max-age=31536000` (immutable)
- HLS manifest: `Cache-Control: public, max-age=5` (updated as live or changing)

### Metadata Database

| Entity | Storage | Rationale |
|---|---|---|
| Video metadata (title, desc, tags) | PostgreSQL / Aurora | ACID, full-text search via pg_trgm |
| User-video relationship (likes, views) | Cassandra | Write-heavy, wide column |
| Comments | Cassandra / Spanner | Append-heavy, partitioned by video_id |
| View counters | Redis (async flush) | High-frequency increment, batch flush to DB |

### Comment / Like Counters (Write-Heavy)
```
Naive: UPDATE videos SET like_count = like_count + 1 WHERE id = ?
Problem: 100K concurrent likes on viral video = lock contention

Solution — Redis counter + async flush:
  INCR video:{id}:likes  (Redis, sub-ms)
  Background job every 30s:
    read counter from Redis
    UPDATE videos SET likes = ? WHERE id = ?
    (or use Kafka event → consumer → DB write)

Exact count vs approximate count trade-off:
  HyperLogLog for approximate unique views (< 1% error, 12 KB memory)
  Redis counter for exact likes (integer, small)
```

### Recommendation Engine Sketch

```
Signals:
  - Watch history (70%+ completion = strong positive signal)
  - Likes, shares, comments
  - Watch time per session
  - Collaborative filtering: "users who watched A also watched B"

Architecture:
  Offline (batch, daily):
    Spark ALS (matrix factorisation) on watch history
    → User embeddings (512-dim) stored in feature store

  Online (real-time):
    Candidate generation: ANN search (Faiss/ScaNN) on user embedding
    Ranking: LightGBM / two-tower neural net
    Re-ranking: diversity, freshness, advertiser bid

  Serving: < 100ms budget → pre-compute top-100 candidates per user
```

### SSAI — Server-Side Ad Insertion

```
Without SSAI: client-side ad request is blockable by ad blockers.

SSAI flow:
  1. Client requests video stream
  2. Origin server splices ad segments into HLS manifest on the fly
  3. Ads are stitched as regular video segments (same codec, bitrate)
  4. Ad tracking beacons fired server-side (quartile events)

Manifest manipulation:
  Original: seg1.ts, seg2.ts, seg3.ts ...
  With ad:  seg1.ts, ad_preroll_1.ts, ad_preroll_2.ts, seg2.ts ...
```

### Hot Content vs Cold Content Tiering

| Tier | Storage | Access pattern | Cost |
|---|---|---|---|
| Hot (< 24h old, viral) | CDN + S3 Standard | Millions of reads/min | High |
| Warm (< 30 days) | S3 Standard | Thousands of reads/min | Medium |
| Cool (30–180 days) | S3 Infrequent Access | Hundreds of reads/day | Low |
| Cold (> 180 days) | S3 Glacier | Occasional | Very low |

Lifecycle policy: automatic transition based on object age and access frequency.

---

## .NET 8 Code Snippet — View Counter with Redis + Async Flush

```csharp
public class ViewCounterService(IDatabase redis, IVideoRepository repo)
{
    // Called on every video play event (high-frequency)
    public async Task IncrementViewAsync(string videoId)
    {
        string key = $"views:{videoId}";
        await redis.StringIncrementAsync(key);
    }

    // Background job: IHostedService, runs every 30 seconds
    public async Task FlushCountersAsync(CancellationToken ct)
    {
        // Scan for all view counter keys
        var server = redis.Multiplexer.GetServer(redis.Multiplexer.GetEndPoints()[0]);
        await foreach (var key in server.KeysAsync(pattern: "views:*"))
        {
            if (ct.IsCancellationRequested) break;

            string videoId = key.ToString().Replace("views:", "");
            long delta = (long)await redis.StringGetDeleteAsync(key);
            if (delta > 0)
                await repo.IncrementViewCountAsync(videoId, delta);
        }
    }
}
```

---

## .NET 8 Code Snippet — Transcoding Job Dispatch

```csharp
public record TranscodeJob(string VideoId, string RawS3Key, Resolution[] Targets);
public record Resolution(int Width, int Height, int BitrateKbps, string Codec);

public class TranscodingOrchestrator(IMessageBus bus)
{
    private static readonly Resolution[] StandardTargets =
    [
        new(3840, 2160, 12_000, "h265"),
        new(1920, 1080,  4_000, "h264"),
        new(1280,  720,  2_000, "h264"),
        new( 854,  480,  1_000, "h264"),
        new( 640,  360,    500, "h264"),
    ];

    public async Task DispatchAsync(string videoId, string rawS3Key)
    {
        // Each resolution is an independent, retryable task
        foreach (var res in StandardTargets)
        {
            await bus.PublishAsync("transcode-jobs", new TranscodeJob(
                videoId, rawS3Key, [res]));
        }
    }
}
```

---

## Key Trade-offs

| Decision | Option A | Option B | Recommendation |
|---|---|---|---|
| Streaming protocol | HLS | DASH | HLS for Apple; DASH elsewhere; both in practice |
| Transcode trigger | Sync in upload handler | Async via queue | Always async — upload ACK fast, process in background |
| View counting | DB increment | Redis + flush | Redis; DB can't handle 100K increments/s per video |
| Recommendation | Pure collaborative filtering | Hybrid (CF + content) | Hybrid; CF fails for new users/videos (cold start) |
| CDN caching | Long-lived (max-age: 1 year) | Short-lived | Long-lived for segments (immutable); short for manifests |
| Storage tiering | All in S3 Standard | Lifecycle policies | Lifecycle policies; Glacier for long tail saves 90% cost |
| Ad delivery | Client-side | SSAI | SSAI for ad-block resistance; client-side for simple setups |

---

## Interview Checklist

- [ ] Describe the two paths: write pipeline (upload → transcode → S3) vs read path (CDN → client)
- [ ] Explain chunked/resumable upload and why it matters for large files
- [ ] Detail the transcoding DAG: multiple renditions, independent tasks, idempotent retries
- [ ] Explain HLS/DASH: manifests, 2-second segments, adaptive bitrate algorithm
- [ ] Discuss CDN Zipf distribution: top 0.1% content served from all PoPs
- [ ] Describe hot/warm/cold tiering with S3 lifecycle policies
- [ ] Cover write-heavy counters: Redis INCR + async flush pattern
- [ ] Explain SSAI: ad stitching at manifest level, server-side beacon tracking
- [ ] Sketch recommendation pipeline: offline ALS embeddings + online ANN + re-ranking
- [ ] Mention QUIC/HTTP3 for segment delivery (YouTube's approach)
- [ ] Address the cold-start problem in recommendations (new user, new video)
- [ ] Estimate scale: YouTube ingests 500 hours/minute of video; Netflix serves 700K streams/s peak

---

## Cross-References

- **Day 31** — Kafka for transcoding job queue; Flink for real-time watch event processing
- **Day 32** — Consistent hashing for CDN origin selection; sharding metadata DB by video_id
- **Day 34** — Cache-aside pattern for metadata; write-through for CDN manifests
- **Day 35** — Crawler discovers video metadata pages; same URL dedup + Bloom filter
- **Day 38** — Fanout pattern for video notification to subscriber feeds
- **Day 41** — Stories/short-video have same upload pipeline; CDN tiering identical
