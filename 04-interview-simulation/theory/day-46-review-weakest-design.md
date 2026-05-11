# Day 46 — Review Your Weakest Design

## Key Concepts
- Deliberate practice: identify the area where you scored lowest in prior mocks
- Anti-patterns are as important to know as patterns
- Reviewing failure cases is higher ROI than re-reading what you know well
- Structured debrief: What did I miss? Why? How do I fix it?

## Architecture Notes — Common Weak Spots by Category

| Weak Area | Typical Miss | Fix |
|-----------|-------------|-----|
| Data modelling | Wrong DB choice | Apply DB selection matrix (Day 3) |
| Scalability | No sharding plan | Always mention shard key + hotspot mitigation |
| Consistency | Ignoring CAP tradeoffs | State explicitly: "I'll accept eventual consistency here because..." |
| Estimation | Skipping numbers | Use QPS formula every time |
| Communication | Jumping to solution | Spend 5 min on requirements first |
| Depth | Surface-level answers | Pick one component and go deep unprompted |

## Trade-offs

| Approach A — Broad coverage | Approach B — Deep on one area |
|---|---|
| Shows range | Shows real engineering depth |
| Risk: shallow on everything | Risk: miss an expected topic |
| Good for junior roles | Expected at senior/staff level |
| Balance: broad sketch + one deep dive | Preferred strategy |

## RANCS Walkthrough — Self-Assessment
- **R** — What requirements did I miss in my weakest mock?
- **A** — Did my architecture match the requirements, or did I over-engineer?
- **N** — Did I produce concrete numbers? Were they reasonable?
- **C** — Did I name all major components and explain their role?
- **S** — Did I address the hardest scaling challenge (hotspots, replication lag, fanout)?

## Mistakes to Avoid
- Reviewing only what you're comfortable with
- Not writing down your weak spots after each mock
- Treating all topics equally (focus on highest-impact gaps)
- Skipping the "why" — understand root cause of each miss
- Not re-attempting the same problem after fixing the gap

## Reflection
> Pick your single worst mock topic. Redesign it from scratch today. Score yourself against the rubric in Day 56. That delta is your growth.
