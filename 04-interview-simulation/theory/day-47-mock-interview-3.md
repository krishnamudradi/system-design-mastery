# Day 47 — Mock Interview 3: Design a Ride-Sharing Platform

## Key Concepts
- Geospatial indexing (Geohash / S2 cells / QuadTree)
- High-frequency location updates (driver heartbeat every 4 sec)
- Trip matching (nearest available driver within radius)
- Surge pricing (heat-map aggregation)
- Real-time tracking via WebSocket

## Architecture Notes
```
Driver App → Location Service (Redis Geo) ← Matching Service
Rider App  → Trip Service (Postgres)      → Notification Service
                    ↓
              Payment Service (Saga)
                    ↓
              Analytics (Kafka → Flink)
```
- Driver location: Redis GEOADD every 4s, TTL 30s (auto-expire offline drivers)
- Matching: GEORADIUS query, filter available, rank by ETA (external ETA engine)
- Trip state machine: REQUESTED → MATCHED → PICKUP → IN_PROGRESS → COMPLETED

## Trade-offs

| Approach A — Geohash grid | Approach B — S2 cell hierarchy |
|---|---|
| Simple string prefix search | Multi-resolution hierarchy |
| Fixed cell size, hotspot risk | Adaptive cell sizes |
| Easy to implement | Used by Google, Uber |
| Good for even distribution | Better for dense urban areas |

## RANCS Walkthrough
- **R** — Match riders to drivers, real-time tracking, surge pricing, payment
- **A** — Location svc + Matching svc + Trip svc + Payment svc + Notification svc
- **N** — 10M rides/day = 116/sec; 1M active drivers × heartbeat/4s = 250K loc updates/sec
- **C** — Redis Geo, PostgreSQL (trips), Kafka (events), WebSocket gateway, ETA engine
- **S** — Shard by geo-region; Redis cluster for location; Kafka partitioned by region

## Mistakes to Avoid
- Using a relational DB for driver location updates (250K writes/sec)
- Forgetting driver TTL → ghost drivers appearing after going offline
- No surge pricing explanation → missed opportunity to show product thinking
- Polling instead of WebSocket for real-time tracking
- Not addressing the matching timeout (what if no driver found in 30s?)

## Reflection
> The hardest question: "How do you handle 250K location updates/sec?" Answer: Redis cluster with geo commands, partitioned by region. Each region fits in one Redis shard's memory.
