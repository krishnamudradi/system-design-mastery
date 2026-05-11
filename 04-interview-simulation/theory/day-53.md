# Day 53 — Mock Design: Real-Time Leaderboard (Gaming/Finance)

> **TLDR**
> A real-time leaderboard is a Redis sorted-set problem at its heart, but the interesting design challenges are sharding for global scale, time-windowed leaderboards, fan-out on rank change, and the approximate-vs-exact rank trade-off. Score updates at 10K/s and top-K queries in < 10ms are achievable with the right data structure — but naively sharding ZADD across keys creates a ranking problem that requires a merge step.

---

## 45-Minute Mock Walkthrough

### Phase R — Requirements (Minutes 0–7)

**Clarifying questions and answers:**

| Question | Answer |
|----------|--------|
| Scope? | Per-game leaderboard + global cross-game leaderboard |
| Score update rate? | 10K score updates/second globally |
| Top-K query? | Top 1,000 players globally, updated in real time |
| Time windows? | All-time, daily, weekly |
| Notifications? | Notify user when they enter/leave top 100 |
| User's own rank? | Must know "you are rank 42,318" even outside top 1,000 |
| Approximate rank acceptable? | Yes for global rank; exact for top 1,000 |
| Scale? | 50M players per game, 500 concurrent games |

**Requirement table:**

```
┌──────────────────────────────────────────────────────────────────────┐
│ REQUIREMENT TABLE — Real-Time Leaderboard                            │
├─────────────────────┬────────────────────────────────────────────────┤
│ Functional          │                                                │
│  ZADD score         │ Update player score atomically                 │
│  ZREVRANGE top-K    │ Retrieve top-K players by score                │
│  ZRANK user         │ Get user's own rank                            │
│  Time windows       │ Hourly, daily, weekly, all-time leaderboards   │
│  Rank-change notify │ Push notification when user enters top 100     │
├─────────────────────┼────────────────────────────────────────────────┤
│ Non-Functional      │                                                │
│  Score update QPS   │ 10K writes/s per game                          │
│  Top-K read latency │ P99 < 10ms                                     │
│  Rank read latency  │ P99 < 50ms (can be approximate for large N)    │
│  Availability       │ 99.9% — stale leaderboard is acceptable        │
├─────────────────────┼────────────────────────────────────────────────┤
│ Out of Scope        │ Anti-cheat, spectator view, per-level boards    │
└─────────────────────┴────────────────────────────────────────────────┘
```

---

### Phase A — Architecture (Minutes 7–17)

```
Game Server / Client
        │ gRPC / REST
        ▼
┌─────────────────┐
│   Score API     │ ← Validates scores, applies delta
└────────┬────────┘
         │ ZADD
         ▼
┌───────────────────────────────────────────────────────┐
│               Redis Cluster                           │
│                                                       │
│  Key pattern: lb:{game_id}:{window}                   │
│  Example:     lb:game123:all-time   (ZSET)            │
│               lb:game123:daily      (ZSET + TTL)      │
│               lb:global:all-time    (ZSET, sharded)   │
│                                                       │
└────────────────────────────┬──────────────────────────┘
                             │ ZREVRANGE / ZRANK
                             ▼
┌─────────────────┐      ┌──────────────────────┐
│  Leaderboard    │      │  Rank Change         │
│  Read API       │      │  Detector Service    │
│  (cached)       │      │  (fan-out on update) │
└─────────────────┘      └──────────┬───────────┘
                                    │ Kafka: rank.changed
                                    ▼
                         ┌────────────────────┐
                         │  Notification      │
                         │  Service (Day 50)  │
                         └────────────────────┘
                                    │
                         ┌──────────┴────────────┐
                         ▼                       ▼
                  ┌──────────────┐     ┌──────────────────┐
                  │  Score DB    │     │  Analytics Store │
                  │  (Postgres   │     │  (Cassandra for  │
                  │   source of  │     │  score history)  │
                  │   truth)     │     └──────────────────┘
                  └──────────────┘
```

---

### Phase N — Capacity Estimates (Minutes 17–22)

```
Score updates:
  10K writes/s per game × 500 games = 5M writes/s global
  But games are independent → each Redis shard handles one or more games
  10K ZADD/s is well within a single Redis node capacity (200K ops/s)

Top-K reads:
  Each game: ZREVRANGE lb:game123:all-time 0 999 → O(K + log N)
  At 50M members, log(50M) ≈ 26 comparisons — fast
  Read QPS: 1K reads/s per game (polling every 5s)

Memory per leaderboard:
  50M players × (8 bytes score + 8 bytes member ID + 11 bytes overhead) ≈ 1.3 GB per ZSET
  Per game: 3 windows × 1.3 GB ≈ 4 GB
  500 games: 500 × 4 GB = 2 TB → Redis Cluster (20 nodes × 128 GB)

Time-windowed TTL:
  Daily ZSET: expires at midnight UTC (EXPIREAT)
  Weekly ZSET: expires at end of week (EXPIREAT)
  All-time: no expiry; archive snapshots to S3 weekly
```

---

### Phase C — Component Deep Dives (Minutes 22–38)

#### Deep Dive 1: Redis Sorted Set Operations

Redis ZSET is purpose-built for leaderboards.

| Operation | Redis command | Time complexity |
|-----------|-------------|----------------|
| Update score | `ZADD lb:game1:all-time {score} {userId}` | O(log N) |
| Increment score | `ZINCRBY lb:game1:all-time {delta} {userId}` | O(log N) |
| Top-K players | `ZREVRANGE lb:game1:all-time 0 999 WITHSCORES` | O(K + log N) |
| User's rank | `ZREVRANK lb:game1:all-time {userId}` | O(log N) |
| User's score | `ZSCORE lb:game1:all-time {userId}` | O(1) |
| Count above threshold | `ZCOUNT lb:game1:all-time {min} +inf` | O(log N) |

```csharp
public class LeaderboardService
{
    private readonly IDatabase _redis;

    public async Task UpdateScoreAsync(string gameId, string userId,
                                        double scoreDelta, CancellationToken ct)
    {
        var key = $"lb:{gameId}:all-time";

        // ZINCRBY: atomically adds delta to existing score (creates entry if absent)
        var newScore = await _redis.SortedSetIncrementAsync(key, userId, scoreDelta);

        // Check if user entered/left top-100 (async, fire-and-forget)
        _ = CheckRankChangeAsync(gameId, userId, newScore);
    }

    public async Task<IList<LeaderboardEntry>> GetTopKAsync(
        string gameId, string window, int k = 1000)
    {
        var key     = $"lb:{gameId}:{window}";
        var entries = await _redis.SortedSetRangeByRankWithScoresAsync(
            key, 0, k - 1, Order.Descending);

        return entries.Select((e, i) => new LeaderboardEntry
        {
            Rank   = i + 1,
            UserId = e.Element.ToString(),
            Score  = e.Score
        }).ToList();
    }

    public async Task<long?> GetUserRankAsync(string gameId,
                                               string userId, string window)
    {
        var key  = $"lb:{gameId}:{window}";
        // ZREVRANK returns 0-based rank; add 1 for 1-based display
        var rank = await _redis.SortedSetRankAsync(key, userId, Order.Descending);
        return rank.HasValue ? rank.Value + 1 : null;
    }
}
```

---

#### Deep Dive 2: Sharding Strategy for Global Leaderboard

**Problem:** A single global ZSET across 500 games × 50M players = 25 billion entries. One Redis node cannot hold this.

**Option A — Shard by game_id (recommended):**
```
Game-level ZSETs are independent → shard by game_id using consistent hashing.
Global leaderboard = ZUNIONSTORE across per-game ZSETs → expensive at scale.
Better: maintain a separate global ZSET updated on each score write.

Key: lb:global:all-time
On each score update: also ZADD lb:global:all-time {newScore} {userId}
Sharding: lb:global:all-time is itself split into 16 shards:
  lb:global:all-time:shard{0..15}
  Shard key = userId % 16
```

**Option B — Skip list merge (for approximate global rank):**
```
Each shard maintains a sorted set of its own users.
Global rank = local rank + estimated count of users with higher score in other shards.
Approximation error: ±(shard_size / total_users) × total = ±1/16 = ~6%
Acceptable per NFR: "approximate rank is OK for large N"
```

---

#### Deep Dive 3: Time-Windowed Leaderboards

```csharp
public async Task UpdateTimeWindowedLeaderboardsAsync(
    string gameId, string userId, double score)
{
    var now     = DateTimeOffset.UtcNow;
    var dayKey  = $"lb:{gameId}:daily:{now:yyyy-MM-dd}";
    var weekKey = $"lb:{gameId}:weekly:{ISOWeek(now)}";

    var batch = _redis.CreateBatch();

    // All-time: no expiry
    _ = batch.SortedSetAddAsync($"lb:{gameId}:all-time", userId, score);

    // Daily: expire at midnight UTC
    var dayExpiry = now.Date.AddDays(1) - now;
    _ = batch.SortedSetAddAsync(dayKey, userId, score);
    _ = batch.KeyExpireAsync(dayKey, dayExpiry);

    // Weekly: expire at end of ISO week
    var weekExpiry = EndOfIsoWeek(now) - now;
    _ = batch.SortedSetAddAsync(weekKey, userId, score);
    _ = batch.KeyExpireAsync(weekKey, weekExpiry);

    batch.Execute();
    await batch.WaitAllAsync();
}
```

---

#### Deep Dive 4: Fan-Out on Rank Change

```
Rank change detection (runs per score update, async):
  1. Get user's new rank:  ZREVRANK lb:{game}:all-time {userId}
  2. Get user's old rank:  Cached in Redis Hash: HGET rank_cache:{game} {userId}
  3. If old_rank > 100 AND new_rank <= 100:
       Publish "rank.entered_top_100" event to Kafka
  4. If old_rank <= 100 AND new_rank > 100:
       Publish "rank.left_top_100" event to Kafka
  5. Update cache: HSET rank_cache:{game} {userId} {new_rank}

Kafka consumer: Notification Service (Day 50) delivers push notification.

Trade-off: checking on every score update at 10K/s is 10K ZREVRANK/s.
At O(log 50M) = 26 ops per ZREVRANK, this is ~260K Redis ops/s — manageable.
Alternative: batch rank checks every 5s (reduces Redis load 50,000×, adds 5s delay).
```

---

#### Deep Dive 5: Approximate vs Exact Rank

| Method | Accuracy | Latency | Use case |
|--------|----------|---------|----------|
| ZREVRANK (Redis) | Exact | O(log N) ≈ 1ms | User's own rank (< 50M players) |
| Sharded ZSET merge | ±6% | O(K log N) per shard + merge | Global rank at 500M+ players |
| Count-based estimate | ±10% | O(log N) | "You are in the top 2% of players" |
| Snapshot-based | 24h stale | O(1) | Historical rank queries |

**For the interview:** state the trade-off explicitly:
```
"For users outside the top 1,000, exact rank requires O(log N) Redis lookup
at 10K/s which is fine for a single game. For the global leaderboard spanning
500 games × 50M players = 25B entries, exact rank is not feasible in real time.
I would use a count-based estimate: rank ≈ ZCOUNT global_key {user_score} +inf.
This gives 'you are in the top X%' which is the display shown by most games."
```

---

### Phase S — Scaling Discussion (Minutes 38–43)

| Bottleneck | Resolution |
|-----------|-----------|
| Single Redis node for one game | Unlikely — 10K ZADD/s is well within capacity |
| Global leaderboard across 500 games | Shard lb:global by user_id; merge at query time |
| Daily/weekly key proliferation | Expire keys automatically; LRU eviction policy |
| Rank change fan-out at 10K/s | Batch into 5-second windows; publish aggregated events |

---

## Debrief + Scoring Rubric

| Dimension | Strong Hire | Hire | No Hire |
|-----------|------------|------|---------|
| Redis ZSET usage | ZADD/ZREVRANGE/ZRANK with time complexity | "Use Redis sorted set" | "Use a database" |
| Time-windowed leaderboards | Per-window key with EXPIREAT | Mentioned | Not addressed |
| Sharding strategy | Hash by game_id; global shard by user_id | "Shard Redis" | Single node assumed |
| Rank change fan-out | Detect delta, publish event, async notify | "Send notification" | Not mentioned |
| Approximate rank | Explain trade-off, use count-based estimate | "It's approximate" | Exact rank only |
| Score update atomicity | ZINCRBY (not ZADD — avoids read-modify-write) | ZADD | Non-atomic update |

---

## Cross-References

- Day 43: RANCS framework — use for the full 45-min structure.
- Day 45: Estimation — ZSET memory sizing is the key estimate.
- Day 47: Deep dive strategies — sharding and approximate rank are the high-signal deep-dives.
- Day 48: Trade-off articulation — exact vs approximate rank is the core trade-off.
- Day 50: Notification service — the rank-change fan-out consumer.

---

## Interview Checklist

- [ ] Use Redis ZSET (sorted set) as the primary data structure — name it immediately.
- [ ] Know the time complexity: ZADD/ZINCRBY = O(log N), ZREVRANGE = O(K + log N).
- [ ] Use ZINCRBY not ZADD for score increments — it is atomic and avoids read-modify-write.
- [ ] Design separate ZSET keys per time window (daily, weekly) with EXPIREAT.
- [ ] Shard the global leaderboard by user_id when player count exceeds single-node capacity.
- [ ] Implement rank change detection and fan-out for "entered top 100" notifications.
- [ ] Explain the approximate rank trade-off for large player counts.
- [ ] Keep score updates in Redis as the hot path; persist to Postgres as source of truth.
- [ ] Estimate Redis memory: 50M members × ~27 bytes ≈ 1.3 GB per ZSET.
- [ ] Name ZREVRANK as the command for getting a user's own rank.
