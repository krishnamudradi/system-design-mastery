# Day 41 — Designing Instagram / Photo Sharing

> **TLDR**
> Instagram is a photo/video sharing platform with a social graph, a feed, and a discovery
> surface. The hardest problems are: a high-throughput write path for photo uploads (CDN-backed
> S3), fan-out for a densely connected follow graph, like/comment counters (write-heavy Redis
> pattern), ephemeral Stories (TTL-based storage), and the Explore page (collaborative filtering
> at scale). The feed is architecturally identical to Twitter's — fanout-on-write for normal
> users, fanout-on-read for celebrities.

---

## Key Concepts

### High-Level Architecture

```
  Upload Path                              Read Path (Feed / Explore)
  ───────────                              ──────────────────────────
  User uploads photo                       User opens feed
    │                                        │
    ▼                                        ▼
  Upload API (chunked, TUS)              Feed Service
    │                                        │
    ├──► S3 (original + resized)             ├──► Redis feed cache (sorted set)
    │    (via CDN pre-signed URL)            │    (same as Twitter fanout model)
    │                                        │
    ├──► Media Processing Worker             ├──► Hydration Service
    │    (resize: 1080px, 640px, thumb)      │    (attach photo URLs, like counts)
    │                                        │
    ├──► Post DB (Cassandra)                 └──► CDN (serve photo/video bytes)
    │
    ├──► Fanout Service (feed distribution)
    │
    └──► Elasticsearch (hashtag indexing)
```

### Photo Upload Pipeline

```
Step 1: Client requests pre-signed S3 URL
  POST /upload/init
  Response: { upload_url: "https://s3.amazonaws.com/...", post_id: "abc123" }

Step 2: Client uploads directly to S3 (bypasses our servers, ~10× faster)
  PUT {upload_url}  Content-Type: image/jpeg

Step 3: S3 triggers Lambda / SQS event
  → Media Processing Worker:
      Resize to [ 1080px, 640px, 150px thumbnail ]
      Apply content moderation (ML: nudity/violence detection)
      Extract EXIF data (remove GPS if privacy setting)
      Store variants: s3://media/{post_id}/1080.jpg, 640.jpg, thumb.jpg
      Write CDN URL to post metadata

Step 4: Fanout Service
  Mark post as "ready" → trigger fanout to follower feeds
```

### Follow Graph — Adjacency List in Cassandra

```
Two tables (denormalized for query patterns):

-- Who does user X follow?
CREATE TABLE following (
  user_id    UUID,
  followee_id UUID,
  followed_at TIMESTAMP,
  PRIMARY KEY (user_id, followee_id)
) WITH CLUSTERING ORDER BY (followed_at DESC);

-- Who follows user X?
CREATE TABLE followers (
  user_id     UUID,
  follower_id UUID,
  followed_at TIMESTAMP,
  PRIMARY KEY (user_id, follower_id)
);

Query followee list for fanout: SELECT followee_id FROM following WHERE user_id = ?
Query follower count:           SELECT COUNT(*) FROM followers WHERE user_id = ?
```

Alternative for multi-hop queries (mutual friends, PYMK — People You May Know):
Use a graph database like Neo4j or a custom in-memory adjacency list.

### News Feed Generation

```
Fanout-on-write (same as Twitter, Day 38):
  When Alice posts:
    1. Get Alice's followers (from Cassandra)
    2. For each follower: ZADD feed:{follower_id} {post_timestamp} {post_id}
    3. Trim to top 500 posts: ZREMRANGEBYRANK feed:{follower_id} 0 -501
    4. Set TTL: 7 days

Fanout-on-read (celebrities):
  If Alice has > 1M followers: don't fanout; merge on read
  On feed load: load pre-computed feed + fetch latest posts from celebrity followees

Instagram ML re-ranking:
  Raw feed = chronological top 500 from Redis
  ML model re-ranks by predicted engagement (likes, comments, shares)
  Signals: recency, relationship strength, content type preference, session context
```

### Like / Comment Counters — Redis + Async Flush

```
Naive: UPDATE posts SET like_count = like_count + 1 WHERE id = ?
Problem: viral post getting 100K likes/min → lock contention

Solution:
  INCR post:{id}:likes   (Redis atomic increment, sub-ms)
  SADD post:{id}:likers {user_id}  (for dedup: user can't like twice)

  Background flush (every 60s):
    for each dirty counter key:
        delta = GET + DEL post:{id}:likes (atomic: GETDEL)
        UPDATE posts SET like_count = like_count + {delta} WHERE id = ?

  Read path:
    like_count = DB base count + Redis delta (read both, sum)
```

### Discover / Explore — Collaborative Filtering Sketch

```
Goal: show content user hasn't seen but will enjoy.

Input signals:
  - Accounts followed
  - Posts liked / saved
  - Time spent viewing
  - Hashtags interacted with

Collaborative filtering (item-based):
  item_similarity = cosine_similarity(post_engagement_vectors)
  "Users who liked post A also liked post B" → recommend B to users who liked A

Two-tower neural network (Instagram's approach):
  Tower 1: User embedding (512-dim): watch history, likes, follows
  Tower 2: Item embedding: content type, hashtags, author embedding
  Score = dot_product(user_emb, item_emb)

Pipeline:
  Offline (daily batch):
    Spark: compute embeddings → store in feature store (Redis / Feast)
  Online (real-time):
    Candidate generation: ANN search (Faiss) on user embedding
    Re-ranking: LightGBM with real-time features (trending, time-of-day)
```

### Stories — TTL-Based Storage

```
Stories expire after 24 hours.

Schema (Cassandra with TTL):
  CREATE TABLE stories (
    user_id    UUID,
    story_id   UUID,
    media_url  TEXT,
    created_at TIMESTAMP,
    PRIMARY KEY (user_id, created_at)
  ) WITH default_time_to_live = 86400;  -- 24-hour TTL

  Story media: S3 object with lifecycle rule → delete after 48h (24h buffer)

Story views:
  Redis set: story_views:{story_id} → SET of viewer user_ids
  TTL = 48h (extra buffer)
  Count: SCARD story_views:{story_id}

Story ordering in tray:
  ZADD story_tray:{user_id} {latest_story_ts} {author_id}
  Show accounts with unseen stories first (client tracks seen story_ids locally)
```

### Hashtag Search — Elasticsearch

```
On post creation:
  Extract hashtags from caption (regex: #\w+)
  Index in Elasticsearch:
    { post_id, author_id, hashtags: ["travel", "nyc"], media_url, like_count, created_at }

Search query:
  GET /search?q=%23travel
  ES query: { "term": { "hashtags": "travel" } }
  Sort by: recency + engagement score (like_count × 0.3 + comment_count × 0.5)

Trending hashtags:
  Count-Min Sketch (same as Twitter Day 38) on hashtag stream
  Flink 1-hour tumbling window → top 100 trending hashtags → cached in Redis

Hashtag pages:
  Top posts: ML-ranked by engagement
  Recent posts: chronological stream
```

---

## .NET 8 Code Snippet — Like Counter with Redis INCR + Dedup

```csharp
public class LikeService(IDatabase redis, IPostRepository postRepo)
{
    // User likes a post — idempotent
    public async Task<bool> LikeAsync(long postId, long userId)
    {
        string likersKey = $"post:{postId}:likers";
        string counterKey = $"post:{postId}:likes";

        // SADD returns 1 if added, 0 if already present (dedup)
        long added = await redis.SetAddAsync(likersKey, userId);
        if (added == 0) return false; // already liked

        await redis.StringIncrementAsync(counterKey);
        await redis.KeyExpireAsync(likersKey, TimeSpan.FromDays(7));
        return true;
    }

    // Background flush — runs every 60 seconds via IHostedService
    public async Task FlushLikeCountsAsync()
    {
        var server = redis.Multiplexer.GetServer(
            redis.Multiplexer.GetEndPoints()[0]);

        await foreach (var key in server.KeysAsync(pattern: "post:*:likes"))
        {
            string postIdStr = key.ToString().Split(':')[1];
            if (!long.TryParse(postIdStr, out long postId)) continue;

            // Atomically get and delete the delta
            long delta = (long)(await redis.StringGetDeleteAsync(key));
            if (delta > 0)
                await postRepo.IncrementLikeCountAsync(postId, delta);
        }
    }
}
```

---

## .NET 8 Code Snippet — Story Expiry with Cassandra TTL

```csharp
public class StoryRepository(ISession cassandra)
{
    private static readonly PreparedStatement _insert = cassandra.Prepare(
        "INSERT INTO stories (user_id, story_id, media_url, created_at) " +
        "VALUES (?, ?, ?, ?) USING TTL 86400"); // 24-hour TTL

    private static readonly PreparedStatement _getActive = cassandra.Prepare(
        "SELECT * FROM stories WHERE user_id = ? " +
        "AND created_at > ? ORDER BY created_at DESC LIMIT 20");

    public async Task CreateAsync(Guid userId, Guid storyId, string mediaUrl)
    {
        var bound = _insert.Bind(userId, storyId, mediaUrl,
            DateTimeOffset.UtcNow.UtcDateTime);
        await cassandra.ExecuteAsync(bound);
    }

    public async Task<IEnumerable<Story>> GetActiveStoriesAsync(Guid userId)
    {
        var cutoff = DateTimeOffset.UtcNow.AddHours(-24).UtcDateTime;
        var rs = await cassandra.ExecuteAsync(_getActive.Bind(userId, cutoff));
        return rs.Select(row => new Story(
            row.GetValue<Guid>("story_id"),
            row.GetValue<string>("media_url"),
            row.GetValue<DateTimeOffset>("created_at")));
    }
}

public record Story(Guid StoryId, string MediaUrl, DateTimeOffset CreatedAt);
```

---

## Key Trade-offs

| Decision | Option A | Option B | Recommendation |
|---|---|---|---|
| Feed generation | Fanout-on-write | Fanout-on-read | Hybrid: write for < 1M followers, read for celebrities |
| Follow graph | MySQL (relational) | Cassandra (adjacency list) | Cassandra; write-heavy, partition by user_id |
| Like counter | DB increment | Redis INCR + flush | Redis; DB can't sustain viral post throughput |
| Stories TTL | Application-level delete | Cassandra TTL | Cassandra TTL; automatic, no cron job needed |
| Explore ranking | Chronological | ML re-ranking | ML re-ranking; significantly higher engagement |
| Hashtag search | DB LIKE query | Elasticsearch | Elasticsearch; full-text, faceted, scalable |
| Media upload | Via app server | Direct S3 pre-signed URL | Direct S3; bypasses servers, 10× faster |

---

## Interview Checklist

- [ ] Describe photo upload pipeline: pre-signed S3 URL, client direct upload, S3 event trigger
- [ ] Explain media processing worker: resize, content moderation, EXIF stripping
- [ ] Describe Cassandra follow graph: two tables (following, followers) partitioned by user_id
- [ ] Explain feed fanout (identical to Twitter Day 38): hybrid push/pull with celebrity threshold
- [ ] Cover like/comment counters: Redis INCR + SADD for dedup + async DB flush
- [ ] Describe Explore/Discover: two-tower neural network, offline ALS, online ANN re-ranking
- [ ] Explain Stories: Cassandra TTL-based expiry, 24-hour lifecycle, story tray ordering
- [ ] Cover hashtag indexing in Elasticsearch and trending via Count-Min Sketch
- [ ] Mention CDN for media serving: image variants at 1080px, 640px, 150px thumbnail
- [ ] Address the cold-start problem for new users in the recommendation engine
- [ ] Discuss content moderation pipeline: ML classification on upload, human review queue
- [ ] Estimate scale: Instagram 2B MAU, 100M posts/day, 4.2 billion likes/day

---

## Cross-References

- **Day 31** — Kafka + Flink for real-time hashtag trending and story view analytics
- **Day 32** — Cassandra sharding by user_id for follow graph; S3 key partitioning for media
- **Day 34** — Cache-aside for post metadata; write-through for CDN image variants
- **Day 37** — Video Reels use identical transcoding DAG and HLS streaming pipeline
- **Day 38** — Feed fanout model is identical to Twitter home timeline; re-read Day 38 together
- **Day 40** — Instagram DMs use same WebSocket + Cassandra stack as WhatsApp
