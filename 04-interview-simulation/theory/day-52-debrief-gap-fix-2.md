# Day 52 — Debrief & Gap Fix 2 (Post Mock-4)

## Key Concepts
- Second debrief focuses on depth, not just coverage
- By now, architecture breadth should be solid — gaps are in trade-off articulation
- Pattern: score yourself on 5 dimensions, target the lowest two
- "Would a senior engineer at FAANG be satisfied with this answer?"

## Architecture Notes — Scoring Rubric (1–5 per dimension)

| Dimension | What 5/5 looks like |
|-----------|---------------------|
| Requirements | Asked 5+ clarifying questions, separated functional vs NFR |
| Estimation | QPS + storage + bandwidth calculated, linked to design |
| Architecture | All major components named, data flows clear |
| Deep dive | One component explained at implementation level |
| Trade-offs | Compared ≥2 approaches with explicit pros/cons |

## Trade-offs

| Approach A — Spend extra time on breadth | Approach B — Spend extra time on depth |
|---|---|
| Safer, covers more ground | Higher ceiling score |
| Risk: no component fully justified | Risk: miss a component entirely |
| L5 expectation | L6/Staff expectation |
| Adjust based on your target level | Know your target level |

## RANCS Walkthrough — Mock 4 Debrief
- **R** — Did I ask about sync frequency, file size limits, offline support, sharing model?
- **A** — Did I separate Metadata Svc from Upload Svc from Sync Svc?
- **N** — Did I estimate 12K uploads/sec and 5 PB/day storage?
- **C** — Did I mention chunking, SHA-256 dedup, S3, CDN, Kafka?
- **S** — Did I address sharding metadata by user_id and S3's native scaling?

## Mistakes to Avoid
- Skipping the rubric and just "feeling" how it went
- Not identifying which dimension to focus on next
- Conflating depth with verbosity (depth = implementation detail, not word count)
- Re-doing designs you already did well instead of your weak area
- Ignoring communication style (clarity, confidence, conciseness)

## Reflection
> At this stage of the 60-day plan, knowledge is rarely the bottleneck. Practice speaking the design out loud, timed, without notes. That's where the final 20% of your score lives.
