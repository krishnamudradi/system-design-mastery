# Day 48 — Debrief & Gap Fix (Post Mock-3)

## Key Concepts
- Structured debrief turns mock failures into durable knowledge
- Gap analysis: separate "didn't know" from "knew but didn't say"
- Fix the communication gap first — it yields fastest score improvement
- Pattern: miss → root cause → targeted fix → re-test

## Architecture Notes — Debrief Template

```
After each mock, fill this in within 10 minutes:

1. What requirement did I miss or misunderstand?
2. Was my high-level diagram complete? What was missing?
3. Did I produce estimates? Were they correct order-of-magnitude?
4. Which component did I deep-dive? Was it the right one?
5. What trade-off did I articulate poorly?
6. What would the interviewer have wanted to hear that I didn't say?
```

## Trade-offs

| Approach A — Fix knowledge gaps (read more) | Approach B — Fix communication gaps (practice saying it) |
|---|---|
| Addresses "didn't know" misses | Addresses "knew but didn't say" misses |
| Takes days to absorb | Improves within hours of practice |
| Necessary for new concepts | Higher ROI for experienced engineers |
| Do both, but prioritise B first | Do both |

## RANCS Walkthrough — Applied to Mock 3 Debrief
- **R** — Did I ask about scale (drivers, cities, peak times)?
- **A** — Did I draw the Location, Matching, Trip, and Payment services separately?
- **N** — Did I calculate 250K loc updates/sec and call out Redis as the solution?
- **C** — Did I mention WebSocket gateway, Kafka, ETA engine?
- **S** — Did I propose geo-based sharding and Redis cluster?

## Mistakes to Avoid
- Doing the debrief hours later (memory fades)
- Only noting what went wrong, not what went right
- Treating debrief as journaling — it must produce an action item
- Re-reading theory without re-attempting the design
- Skipping debrief when you think you did well (calibration matters)

## Reflection
> "I knew that" is not the same as "I said that clearly under pressure." The debrief reveals which category your misses fall into — that determines your fix.
