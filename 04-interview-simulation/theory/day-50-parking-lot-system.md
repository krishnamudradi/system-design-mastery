# Day 50 — Parking Lot System

## Key Concepts
- Multi-level, multi-type slot management (compact, large, handicapped, EV)
- Entry/exit ticketing with real-time availability tracking
- Fee calculation (hourly, flat, overnight, EV charging add-on)
- Concurrency: two cars targeting the same last slot
- Scalability from single lot → national chain

## Architecture Notes
```
Entry Gate → Ticket Service → Slot Assignment (in-memory + DB)
Exit Gate  → Fee Calculator → Payment Service
                    ↓
              Availability Service (Redis counters per floor/type)
                    ↓
              Display Boards (WebSocket push)
```
- Slot availability: Redis DECR/INCR per slot type per floor, atomic
- Ticket: UUID barcode, entry_time, slot_id, vehicle_plate
- Fee: (exit_time - entry_time) × rate_per_hour, rounded up to nearest 30 min

## Trade-offs

| Approach A — DB as source of truth for availability | Approach B — Redis counters + async DB sync |
|---|---|
| Strong consistency | Eventual consistency (acceptable) |
| Slower under high concurrency | Sub-ms read/write |
| Risk of DB becoming bottleneck | Redis can fail → need persistence (AOF) |
| For small single lots | For large multi-lot chains |

## RANCS Walkthrough
- **R** — Track slot availability, assign on entry, calculate fee on exit, support multiple vehicle types
- **A** — Entry/Exit Gates → Ticket Svc → Slot Svc (Redis) → Fee Svc → Payment Svc
- **N** — 1000-slot lot, 500 cars/day, peak 50 entries/hr = <1 req/sec (not scale-critical)
- **C** — Ticket Service, Slot Manager (Redis), Fee Calculator, Payment, Display Board
- **S** — Single lot: simple DB; national chain: shard by lot_id, central reporting DB

## Mistakes to Avoid
- Over-engineering (this is often a warm-up question, not a Google-scale design)
- Not handling concurrent last-slot assignment → two cars get same slot
- Forgetting EV charging and handicapped slot types (shows attention to requirements)
- No fee calculation edge cases (lost ticket, overnight stay)
- Skipping the exit flow entirely

## Reflection
> Parking lot is a classic OOP + light system design hybrid. The interviewer wants to see: slot hierarchy (Vehicle types, Slot types), concurrency handling, and fee calculation logic — not Kafka.
