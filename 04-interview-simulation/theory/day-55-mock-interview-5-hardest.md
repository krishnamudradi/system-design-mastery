# Day 55 — Mock Interview 5: Design a Global Ad-Targeting System (The Hardest One)

## Key Concepts
- Real-time bidding (RTB): <100ms end-to-end latency for bid request → response
- User profiling: demographic, behavioural, contextual signals
- Budget pacing: ensure ad spend is distributed evenly across a day
- Frequency capping: user should not see same ad >N times/day
- Privacy: GDPR, cookie deprecation, differential privacy

## Architecture Notes
```
Publisher → Ad Exchange → [Bidder Service] → DSP (Demand-Side Platform)
                                ↓
                        [User Profile Store] (Redis, <1ms lookup)
                        [Budget Tracker]     (Redis DECR, atomic)
                        [Frequency Cap]      (Redis INCR + TTL)
                        [Targeting Engine]   (bloom filter per segment)
                                ↓
                        [Auction Engine]     (second-price auction)
                                ↓
                        [Win Tracker]        (Kafka → billing)
```
- Bid request lifecycle: receive → lookup user profile → find eligible ads → score → bid → <100ms
- Budget pacing: divide daily budget into per-minute tokens; DECR atomically in Redis
- Frequency cap: Redis key `freq:{userId}:{adId}:{date}` INCR with TTL = midnight

## Trade-offs

| Approach A — Pre-computed user segments | Approach B — Real-time feature computation |
|---|---|
| <1ms lookup (just Redis GET) | Always fresh signals |
| Segments go stale (hours) | Too slow for <100ms RTB |
| Good for daily/hourly batch | Good for post-bid analytics |
| Standard approach for RTB | Used for ML model training |

## RANCS Walkthrough
- **R** — Serve targeted ads in <100ms, cap frequency, pace budget, support 1M bid req/sec
- **A** — Ad Exchange → Bidder → User Profile (Redis) + Budget (Redis) + Targeting + Auction
- **N** — 1M bid req/sec; 300M users × 1KB profile = 300 GB → fits in Redis cluster
- **C** — Bidder, User Profile Store, Segment Store, Budget Pacer, Frequency Cap, Auction, Win Tracker
- **S** — Bidder sharded by geo; Redis cluster for profiles; Kafka for async win/loss tracking

## Mistakes to Avoid
- Designing a batch system for a real-time (<100ms) requirement
- No budget pacing → entire daily budget spent in first hour
- No frequency cap → user sees same ad 1000 times/day
- Ignoring privacy/GDPR → critical for any ad system design
- DB lookups inside the bid critical path (must be Redis or in-memory)

## Reflection
> This is the hardest system to design because it combines real-time constraints, probabilistic data structures, financial accuracy, and privacy. Acing it signals readiness for Staff+ level.
