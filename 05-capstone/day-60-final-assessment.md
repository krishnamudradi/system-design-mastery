# Day 60 — Final Assessment

**Congratulations on completing the 60-day plan.**  
This file is your final self-test. Do it cold — no notes, no looking back.

---

## Part 1 — 20 Rapid-Fire Concept Questions

Answer each in 1–3 sentences from memory. Reveal answers only after completing all 20.

| # | Question | Your Answer |
|---|----------|-------------|
| 1 | What is consistent hashing and why use virtual nodes? | |
| 2 | Explain the difference between strong and eventual consistency. | |
| 3 | What does CAP theorem state? Give an example of a CP system and an AP system. | |
| 4 | How does a token bucket rate limiter work? | |
| 5 | What is the difference between a message queue and a pub-sub system? | |
| 6 | When would you choose Cassandra over PostgreSQL? | |
| 7 | What is a Bloom filter and what are its trade-offs? | |
| 8 | Explain the saga pattern and when you'd use choreography vs orchestration. | |
| 9 | What is a circuit breaker and what are its three states? | |
| 10 | How does a CDN work? What is the difference between push and pull CDN? | |
| 11 | What is the difference between horizontal and vertical scaling? | |
| 12 | Explain write-ahead logging (WAL) and why databases use it. | |
| 13 | What is a leader election and name two algorithms/tools used for it? | |
| 14 | How does Redis handle persistence? Name two modes. | |
| 15 | What is database sharding? What makes a good shard key? | |
| 16 | Explain the difference between L4 and L7 load balancers. | |
| 17 | What is idempotency and why is it critical in distributed systems? | |
| 18 | What is a distributed lock and what is a fencing token? | |
| 19 | Explain the READ/WRITE QPS formula from DAU. | |
| 20 | What is the RANCS framework? Name each step and its time budget. | |

**Score: ___ / 20** — Target: 16+ before your interview.

---

## Part 2 — Full Mock Interview Template (35 Minutes)

**System to design:** *(pick one you haven't done recently)* ___________________________  
**Start time:** _________ **End time:** _________

### Requirements (5 min)
```
Functional requirements (list 5–8):
1.
2.
3.
4.
5.

Non-functional requirements:
- Scale (DAU / QPS target):
- Latency SLO:
- Availability SLO:
- Consistency model:
```

### High-Level Architecture (8 min)
```
Draw or describe the box diagram:
(List services top-down with arrows showing data flow)




Key API endpoints (3–5):
GET/POST/PUT:
```

### Napkin Math (4 min)
```
Write QPS:
Read QPS:
Storage / year:
Bandwidth:
Key insight from numbers (e.g. "cache is essential because read QPS is 100× write"):
```

### Core Components Deep Dive (12 min)
```
Component chosen for deep dive:
Why this one:
Schema / data structure:
Algorithm / key logic:
Failure mode + mitigation:
```

### Scale Discussion (6 min)
```
Shard key + rationale:
Caching strategy + what to cache:
Replication approach:
Hardest bottleneck + solution:
```

### 8-Axis Scoring Rubric

| Axis | Max | Your Score | Notes |
|------|-----|-----------|-------|
| Requirements — completeness & clarification | 10 | | |
| Architecture — correctness & completeness | 10 | | |
| Estimates — QPS, storage, bandwidth present | 10 | | |
| Component depth — one area explained at impl level | 10 | | |
| Trade-offs — ≥2 options compared with justification | 10 | | |
| Scale — sharding, caching, replication addressed | 10 | | |
| Failure handling — at least 1 failure mode covered | 10 | | |
| Communication — clear, structured, no rambling | 10 | | |
| **Total** | **80** | | |

**Score interpretation:**
- 64–80 → Strong hire signal (L5/Senior)
- 48–63 → Hire with reservations (L4/Mid)
- 32–47 → No hire, significant gaps remain
- < 32 → Return to foundations, repeat key modules

---

## Part 3 — Confidence Self-Check

Rate yourself honestly 1–10 on each dimension:

| Dimension | Score (1–10) | Target | Action if Below Target |
|-----------|-------------|--------|----------------------|
| Requirements clarification | | 8 | Re-read Day 44, do 3 more mock openings |
| Napkin math speed | | 8 | Re-do Day 45 drills until fluent |
| Trade-off articulation | | 8 | Re-read Day 48, practice out loud |
| Architecture breadth | | 8 | Re-do speed runs from Day 58 |
| Deep dive depth | | 8 | Pick 2 weak systems, study impl level |
| Communication clarity | | 8 | Record yourself, watch for filler words |
| Behavioral stories | | 8 | Re-do Day 59 rehearsal log |
| Calm under pressure | | 7 | Do 1 mock with a peer who asks hard follow-ups |

---

## Part 4 — Final Readiness Signal

Answer each question. Tally your colour.

| Question | Green | Yellow | Red |
|----------|-------|--------|-----|
| Can I design 10 systems in 45 min from scratch? | Yes, all 10 | 6–9 of them | < 6 |
| Is my mock score ≥ 64/80? | Yes | 48–63 | < 48 |
| Are all 6 behavioral stories rehearsed ≥ 3 times? | Yes | 3–5 stories | < 3 |
| Can I state a trade-off unprompted for any component? | Yes, fluently | Sometimes | Rarely |
| Am I confident with napkin math in under 5 min? | Yes | Slow but correct | Frequently wrong |

**My signal: 🟢 Green / 🟡 Yellow / 🔴 Red**

- **Green** — Schedule interviews this week.
- **Yellow** — 1 more week of targeted practice on red items above.
- **Red** — Return to the specific module where gaps are (foundations/building-blocks/design-heavy).

---

## Next Steps After Day 60

**If interviewing this week:**
- Review Day 57 cheatsheet the morning of your interview
- Do one 20-min speed run from Day 58 the day before
- Sleep 8 hours — recall degrades more than any last-minute study

**Continuing to grow:**
- Contribute a design problem via `.github/ISSUE_TEMPLATE/design-problem.md`
- Read *Designing Data-Intensive Applications* (Kleppmann) — covers foundations at depth
- Read *System Design Interview* Vol 1 & 2 (Alex Xu) — classic interview patterns
- Follow real engineering blogs: Uber, Netflix, Discord, Figma, Cloudflare

**Pay it forward:**
- Run a mock interview for a peer using the Day 58 template
- Open a PR with a new design problem or build project you created

---

> You started Day 1 not knowing consistent hashing.  
> You end Day 60 able to design ride-sharing, ad targeting, and distributed file storage under time pressure.  
> That is a measurable, durable skill. Go get the offer.
