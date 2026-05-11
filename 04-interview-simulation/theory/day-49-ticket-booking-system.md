# Day 49 — Ticket Booking System (Ticketmaster / BookMyShow)

## Key Concepts
- Seat reservation with race condition prevention (optimistic lock vs queue)
- Flash-sale traffic spike (10K req/sec → virtual waiting room)
- Idempotent booking (same user can't book same seat twice)
- Payment saga (reserve seat → charge → confirm; release on failure)
- Read-heavy browse vs write-heavy checkout

## Architecture Notes
```
User → API GW → [Browse Service (cache)] → Event/Seat DB (Postgres)
                → [Booking Service]       → Redis (seat lock, 10-min TTL)
                → [Payment Service]       → Stripe
                → [Notification Service]  → Email/SMS
                → [Queue Service]         → Virtual waiting room (Redis queue)
```
- Seat lock: `SET seat:eventId:seatId userId NX EX 600` (10-min hold)
- Booking: 2-phase — lock seat in Redis, confirm after payment, write to DB
- Virtual waiting room: enqueue users, dequeue N at a time, issue JWT ticket to enter

## Trade-offs

| Approach A — DB row lock (SELECT FOR UPDATE) | Approach B — Redis distributed lock |
|---|---|
| ACID guarantee | Sub-millisecond lock acquire |
| Doesn't scale under high concurrency | Scales horizontally |
| Deadlock risk under load | Lock expiry prevents deadlocks |
| Good for low-traffic events | Required for flash sales |

## RANCS Walkthrough
- **R** — Browse events, select seats, reserve, pay, receive ticket; 99.99% uptime during events
- **A** — Browse (cached), Booking, Payment (saga), Notification, Virtual queue
- **N** — 50K concurrent users for popular event; 5K seat reservations/min peak = 83/sec
- **C** — Redis (locks), Postgres (seats/bookings), Stripe, Kafka (events), CDN (browse)
- **S** — Shard by event_id; Redis cluster; read replicas for browse; CDN for static assets

## Mistakes to Avoid
- Using a DB transaction without row-level locking → race conditions
- No virtual waiting room → system collapses under flash-sale load
- Seat lock without TTL → seats held forever if user abandons
- No idempotency key on payment → double charge on retry
- Forgetting to handle payment failure → seat must be released

## Reflection
> The interviewer will ask: "100K users click 'Book' simultaneously for 1 seat. What happens?" Your answer: virtual queue → rate-limited entry → Redis NX lock → only one succeeds → rest get "sold out" or retry.
