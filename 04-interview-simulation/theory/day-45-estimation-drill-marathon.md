# Day 45 — Estimation Drill Marathon

## Key Concepts
- QPS = (DAU × actions/day) / 86,400
- Storage/year = writes/day × avg_size × 365
- Bandwidth = QPS × avg_response_size
- Read:Write ratio informs caching strategy
- Always round to nearest power of 10 in interviews

## Architecture Notes — Constants to Memorise
| Unit | Value |
|------|-------|
| Seconds/day | 86,400 (~100K) |
| Bytes in 1 GB | 10^9 |
| Bytes in 1 TB | 10^12 |
| RAM read | ~100 ns |
| SSD read | ~100 µs |
| Network round-trip (same DC) | ~500 µs |
| HDD seek | ~10 ms |

## Trade-offs

| Approach A — Estimate high (pessimistic) | Approach B — Estimate low (optimistic) |
|---|---|
| Over-provision, safe for prod | Under-provision, cheaper initially |
| Shows awareness of scale | Risk of under-engineering |
| Preferred in interviews | Only if you justify it explicitly |

## RANCS Walkthrough — Practice Problem: WhatsApp
- **R** — 2B users, 60B messages/day
- **A** — Not applicable for estimation
- **N** — 60B/86400 = ~700K msg/sec; avg 100 bytes → 70 MB/s; storage: 60B × 100B × 365 = ~2.2 PB/year
- **C** — Not applicable for estimation
- **S** — 700K msg/sec needs ~700 Kafka partitions at 1K msg/partition/sec

## Practice Drills
1. **URL shortener** — 100M URLs/day, 500 bytes each → ? storage/year
2. **Instagram** — 500M DAU, 2 posts/day, 2MB/photo → ? storage/year
3. **Netflix** — 200M users, 2 hrs/day, 5 Mbps stream → ? bandwidth
4. **Twitter** — 300M DAU, 3 tweets/day, 280 bytes → ? write QPS

*(Answers: ~18 TB/year | ~730 PB/year | 2 Pbps | ~10K/sec)*

## Mistakes to Avoid
- Forgetting to separate read QPS from write QPS
- Not converting DAU to per-second rates
- Ignoring metadata (only estimating payload, not headers/indexes)
- Giving exact numbers without rounding ("83,564 QPS")
- Not linking estimates back to architecture decisions

## Reflection
> Estimation is not about precision — it's about demonstrating you can reason quantitatively and use the numbers to justify design choices (caching, sharding, replication factor).
