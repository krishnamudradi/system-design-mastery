# Day 38 — Designing Twitter / X — Home Timeline Feed

> **TLDR**
> The home timeline is a ranked, personalised list of tweets from accounts a user follows.
> The hard problem is **fanout**: when someone tweets, how do you get that tweet into the
> timeline of every follower — efficiently, at scale, for both 100-follower accounts and
> 100M-follower celebrities. The canonical answer is **fanout-on-write** for normal users
> (push to follower caches on tweet creation) combined with **fanout-on-read** for celebrities
> (merge celebrity tweets lazily on read). Redis sorted sets are the standard timeline cache.

---

## Key Concepts

### High-Level Architecture

```
  WRITE PATH (tweet)                     READ PATH (timeline)
  ──────────────────                     ────────────────────
  User tweets                            User opens timeline
    │                                      │
    ▼                                      ▼
  Tweet Service                         Timeline Service
    │                                      │
    ├──► Tweet DB (Postgres/Cassandra)     ├──► Redis timeline cache
    │    (stores tweet content)            │    ZREVRANGEBYSCORE → top N tweets
    │                                      │
    └──► Fanout Service ──────────────────►│    Miss or celebrity? ──►
         │                                 │    Merge from tweet DB
         ▼                                 │    + celebrity tweet lookups
       Follow Graph DB                     │
       (get follower list)                 ▼
         │                             Hydration Service
         ▼                             (attach user profiles,
       Write tweet_id to               media URLs, like counts)
       timeline cache for
       each follower
```

### Fanout-on-Write vs Fanout-on-Read

| Strategy | When fanout runs | Read latency | Write latency | Storage |
|---|---|---|---|---|
| **Fanout-on-write (push)** | At tweet creation | O(1) — read from cache | O(followers) | High — copy per follower |
| **Fanout-on-read (pull)** | At timeline read | O(following) — merge | O(1) | Low — no copies |
| **Hybrid** | Push for normal, pull for celebrities | O(1) + O(celeb following) | O(normal followers) | Medium |

Twitter (X) uses the hybrid approach. The cut-off is approximately 1M followers.

### Celebrity / High-Follower Problem
A celebrity with 100M followers tweeting once would trigger 100M Redis writes (fanout storm).

**Hybrid solution:**
```
On tweet:
  if author.followers < CELEBRITY_THRESHOLD (e.g. 1M):
      fanout to all follower timelines (write to Redis)
  else:
      store tweet normally; DO NOT fanout
      Mark author as "celebrity"

On timeline read:
  1. Load pre-computed timeline from Redis (tweets from non-celebrity follows)
  2. For each celebrity the user follows: fetch latest N tweets from tweet DB
  3. Merge and rank the two sets → final timeline
```

**Additional optimisation:** Pre-cache celebrity tweet IDs in a separate Redis key with a
short TTL (60s). All followers share this cache — O(1) warm hit.

### Redis Sorted Set for Timeline Cache

```
Key:   timeline:{user_id}
Score: tweet_id (Twitter snowflake IDs encode timestamp, so score = time ordering)
Value: tweet_id

Operations:
  Fanout write:  ZADD timeline:{follower_id} {tweet_id} {tweet_id}
  Read top 20:   ZREVRANGEBYSCORE timeline:{user_id} +inf -inf LIMIT 0 20
  Trim old:      ZREMRANGEBYRANK timeline:{user_id} 0 -201  (keep top 200)
  TTL:           EXPIRE timeline:{user_id} 604800 (7 days)
```

Memory estimate: 1 billion users × 200 tweet IDs × 8 bytes = ~1.6 TB of Redis.
In practice, only active users (DAU ≈ 250M) need cached timelines.

### Tweet Snowflake ID
```
64-bit tweet ID:
  [41 bits: timestamp ms since epoch] [10 bits: machine ID] [12 bits: sequence]

Benefits:
  - Monotonically increasing → can use as sort key (score) in Redis sorted set
  - Embeds creation time → can filter by time without secondary index
  - Decentralised generation (no central ID service needed)
```

### Tweet Ingestion Pipeline

```
POST /tweet
  │
  ▼
Tweet Service
  │
  ├── Write tweet to MySQL / Cassandra (tweet_id, author_id, text, media_ids, created_at)
  │
  └── Publish to Kafka topic "new-tweets"
        │
        ├── Fanout Consumer: read follower list → ZADD to Redis for each follower
        │
        ├── Search Indexer: index tweet text in Elasticsearch
        │
        ├── Notification Consumer: send push notifications
        │
        └── Analytics Consumer: real-time trending computation
```

### Follow Graph DB

| Option | Schema | Pros | Cons |
|---|---|---|---|
| MySQL | `follows(follower_id, followee_id)` | Simple queries | Slow JOIN on large graphs |
| Cassandra | `followers_by_user(user_id, follower_id)` | O(1) lookup per user | No multi-hop queries |
| Neo4j / graph DB | Native edges | Multi-hop (mutual friends) | Operationally complex at scale |

Twitter/X uses a custom in-memory graph store (FlockDB historically; custom sharded adjacency list now) backed by MySQL.

### Trending Topics — Top-K with Count-Min Sketch

```
Problem: count tweet occurrences of each hashtag across millions of tweets/minute.

Naive: HashMap<hashtag, count> — can't fit all hashtags in memory.

Count-Min Sketch:
  - Fixed-size 2D array (d rows × w columns)
  - d hash functions, one per row
  - Increment: for each row, hash(item) % w → increment cell
  - Query: for each row, hash(item) % w → read cell; return min across rows
  - Error bound: count ± (e/w) × total_events with probability 1 - e^(-d)

Heavy Hitters (Top-K):
  CMS + min-heap of size K
  If new count > min in heap: evict min, insert new item
```

```
Configuration for 1% error with 99% confidence:
  w = ceil(e / ε)  ≈ 2718 (for 1% error, ε=0.01)
  d = ceil(ln(1/δ)) ≈ 5   (for 1% failure probability, δ=0.01)
  Memory: 5 × 2718 × 4 bytes ≈ 54 KB per time window
```

### Real-Time Push — SSE / WebSocket

```
SSE (Server-Sent Events):
  Client → HTTP GET /timeline/stream (long-lived connection)
  Server → push new tweet events as: "data: {tweet_json}\n\n"
  One-directional (server → client)
  Simpler; works through HTTP proxies

WebSocket:
  Full-duplex; used when client also sends data (chat, DMs)
  Twitter uses SSE for home timeline streaming; WS for DMs

Scale:
  Each SSE/WS connection holds open an HTTP connection.
  1M concurrent users → 1M connections.
  Use async I/O (Node.js, Netty, .NET Kestrel) — not one-thread-per-connection.
  Fan-out: Kafka consumer → Redis Pub/Sub → per-user SSE gateway node
```

### Architecture for 1M Concurrent Timeline Streams

```
New tweet
  │
  └──► Kafka "new-tweets"
         │
         ▼
       SSE Fanout Service (subscribes to Kafka)
         │  for each follower:
         │    publish to Redis channel: pubsub:user:{follower_id}
         │
         ▼
       SSE Gateway nodes (1 per 50K connections)
         - each gateway subscribes to Redis Pub/Sub for its connected users
         - pushes tweet event to relevant SSE connection
```

---

## .NET 8 Code Snippet — Fanout Worker

```csharp
public class FanoutWorker(IFollowGraph graph, IDatabase redis, IOptions<FanoutOptions> opts)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        await foreach (var tweet in _kafkaConsumer.ConsumeAsync<Tweet>("new-tweets", ct))
        {
            var followers = await graph.GetFollowerIdsAsync(tweet.AuthorId);

            // Batch Redis pipeline for efficiency
            var batch = redis.CreateBatch();
            var tasks = new List<Task>();

            foreach (long followerId in followers)
            {
                string key = $"timeline:{followerId}";
                // Score = tweet_id (encodes timestamp)
                tasks.Add(batch.SortedSetAddAsync(key, tweet.Id, tweet.Id));
                // Trim to 200 most recent
                tasks.Add(batch.SortedSetRemoveRangeByRankAsync(key, 0, -201));
                // Renew TTL
                tasks.Add(batch.KeyExpireAsync(key, TimeSpan.FromDays(7)));
            }

            batch.Execute();
            await Task.WhenAll(tasks);
        }
    }
}
```

---

## .NET 8 Code Snippet — Count-Min Sketch for Trending

```csharp
public class CountMinSketch(int width = 2718, int depth = 5)
{
    private readonly long[,] _table = new long[depth, width];
    private readonly int[] _seeds = Enumerable.Range(1, depth).ToArray();

    public void Increment(string item)
    {
        for (int i = 0; i < depth; i++)
        {
            int col = Math.Abs(HashWithSeed(item, _seeds[i])) % width;
            _table[i, col]++;
        }
    }

    public long Estimate(string item)
    {
        long min = long.MaxValue;
        for (int i = 0; i < depth; i++)
        {
            int col = Math.Abs(HashWithSeed(item, _seeds[i])) % width;
            min = Math.Min(min, _table[i, col]);
        }
        return min;
    }

    private static int HashWithSeed(string s, int seed)
    {
        // MurmurHash-style: combine default hash with seed
        return HashCode.Combine(s.GetHashCode(), seed);
    }
}
```

---

## Key Trade-offs

| Decision | Option A | Option B | Recommendation |
|---|---|---|---|
| Fanout strategy | Fanout-on-write only | Hybrid (write + read) | Hybrid; write-only fails for celebrities |
| Timeline storage | Redis sorted set | Cassandra timeline table | Redis for hot timelines; Cassandra for cold/offline |
| Follow graph | RDBMS (MySQL) | In-memory adjacency list | In-memory (sharded) backed by MySQL for durability |
| Trending | Exact count (DB) | Count-Min Sketch | CMS; 10-100× smaller memory; ~1% error acceptable |
| Real-time push | Polling | SSE / WebSocket | SSE for feed updates; WS for DMs |
| Tweet ID | UUID | Snowflake | Snowflake; encodes time, enables ordered sorted set |

---

## Interview Checklist

- [ ] Explain fanout-on-write vs fanout-on-read; know the celebrity threshold problem
- [ ] Describe hybrid fanout: push for normal users, pull-merge for celebrities
- [ ] Explain Redis sorted set timeline: ZADD, ZREVRANGEBYSCORE, ZREMRANGEBYRANK
- [ ] Explain Snowflake IDs: timestamp in high bits → natural sort order
- [ ] Describe the tweet ingestion Kafka pipeline and its downstream consumers
- [ ] Explain Count-Min Sketch for trending topics with concrete parameters
- [ ] Cover Top-K algorithm: CMS + min-heap
- [ ] Describe SSE vs WebSocket for real-time timeline streaming
- [ ] Explain the SSE gateway fan-out using Redis Pub/Sub per user
- [ ] Discuss follow graph storage: adjacency list in Cassandra partitioned by user_id
- [ ] Estimate memory: 250M DAU × 200 tweet IDs × 8 bytes ≈ 400 GB Redis
- [ ] Mention timeline cache TTL and cold start (new follower needs timeline rebuild)

---

## Cross-References

- **Day 31** — Kafka for tweet ingestion pipeline; Flink for real-time trending windows
- **Day 32** — Sharding follow graph by user_id; consistent hashing for timeline cache nodes
- **Day 34** — Cache-aside for tweet hydration; rate limiting for tweet storm prevention
- **Day 37** — Video tweet upload uses same chunked upload pipeline as YouTube
- **Day 40** — DMs use WebSocket; similar message delivery patterns as WhatsApp
- **Day 41** — Instagram feed uses identical fanout architecture for photo posts
