# Day 60 — Graduation & What's Next

> **You made it. 60 days of deliberate practice in system design.**  
> Today is not a design challenge. It is a reflection, a self-assessment, and a roadmap for what comes next.

---

## Reflecting on the 60-Day Journey

You started this program as a strong engineer — experienced in building production systems, fluent in C# and .NET, comfortable with SQL Server and relational databases. What this journey gave you was something different: **a structured way to think under pressure**.

FAANG system design interviews are not tests of knowledge. They are tests of how you think when the problem is ambiguous, the scale is enormous, and the interviewer is watching to see if you lead or wait to be led.

Over 60 days, you built:
- **5 working .NET 8 projects** in the foundations module (BTree, LRU Cache, Rate Limiter, Circuit Breaker, Consistent Hashing)
- **5 more projects** in building blocks (PubSub, Redis Lock, API Gateway, WebSocket Chat, Delayed Job Queue)
- **4 design-heavy projects** covering URL shortening, consistent hash load balancing, time series stores, and inverted index search
- **3 interview simulation tools** you can run before every mock interview
- **3 capstone end-to-end designs** at Staff/Principal level (E-Commerce, Real-Time Analytics, Identity Platform)
- **Internalized the RANCS framework** as a reflexive habit

That is 17 runnable .NET 8 builds and 3 full capstone designs — real artifacts you can point to.

---

## Self-Assessment Scorecard

Rate yourself honestly on each dimension. Use this to identify where to focus next.

| # | Dimension | Your Score (1–5) | 5 = Mastered |
|---|-----------|:----------------:|--------------|
| 1 | **Clarifying requirements** — Do you ask 5+ clarifying questions before drawing a single box? | __ | Ask about scale, NFRs, edge cases before anything else |
| 2 | **Napkin math** — Can you estimate QPS, storage, bandwidth in under 3 minutes? | __ | Memorize: 86,400 sec/day; 1M reqs/day = 12 QPS |
| 3 | **API design** — Do you define endpoints before architecture? | __ | Sketch at least 3 endpoints: POST create, GET read, one async |
| 4 | **Data modeling** — Can you sketch a schema for any problem in 2 minutes? | __ | Primary key choice, partition key, indexes |
| 5 | **Read path design** — Do you trace data from client through caches to DB? | __ | Cache-aside, read replicas, CDN layers |
| 6 | **Write path design** — Do you design for durability, ordering, idempotency? | __ | WAL, Kafka, idempotency key on every write |
| 7 | **Failure scenarios** — Can you identify 3+ failure modes without prompting? | __ | What happens when Redis fails? The DB? The downstream API? |
| 8 | **Trade-off articulation** — Do you say "I chose X over Y because...and I gave up Z"? | __ | Never just list tech — always state the trade-off |
| 9 | **Scaling bottlenecks** — Do you identify the next bottleneck at 10× scale? | __ | If reads scale, do writes? If one service, does the DB? |
| 10 | **Multi-region thinking** — Do you address global distribution and replication? | __ | Active-active vs. active-passive; consistency vs. latency |
| 11 | **Conversation driving** — Do you lead the interview or wait to be asked? | __ | Say "Let me move to the core design now" — own the clock |
| 12 | **Time management (45 min)** — Do you finish all RANCS phases? | __ | Practice with a timer every single time |

**Scoring Guide:**

| Total | Interpretation |
|-------|---------------|
| 48–60 | Ready for Staff/Principal interviews. Schedule mock loops now. |
| 36–47 | Strong Senior level. Target 2–4 more weeks of focused practice on weak areas. |
| 24–35 | Good foundation. Repeat Modules 03–04 with 45-min timed sessions. |
| < 24  | Return to Module 01. Work through every design with the timer. |

---

## What FAANG System Design Interviews Actually Look For

This list is based on patterns from interviewer notes published by ex-Googlers, Meta engineers, and Amazon bar raisers. Read it carefully.

### What Gets You Hired (Staff/Principal Level)

1. **You lead.** You don't wait to be prompted. You say: "I'll start with requirements, then napkin math, then the core design." You control the clock.

2. **You make trade-offs explicit.** Not "I'll use Kafka." But: "I'll use Kafka because we need durable replay on processing failure, and I'm accepting higher operational complexity over a simple message queue."

3. **You identify the hard problem.** Interviewers want to see that you know *what's hard* — inventory reservation under contention, exactly-once semantics, token revocation at scale. If you treat the hard part the same as the easy part, they notice.

4. **You go deep on one component.** Breadth gets you to "hire." Depth gets you to "strong hire." Pick one component and go two levels deeper than asked.

5. **You handle failure.** Every system design has failure modes. If the interviewer doesn't bring it up, you do. "Let me briefly discuss what happens when Redis is unavailable..."

6. **You calibrate to scale.** The problem says "design for Twitter." That's 7,000 QPS, not 70. Don't over-engineer a small system or under-engineer a large one.

7. **You quantify.** "Lots of traffic" is a red flag. "500K peak QPS based on 100M DAU * 5 reads/user / 86,400" shows Senior+ thinking.

### What Gets You Rejected

- Drawing architecture before clarifying requirements (automated red flag for interviewers)
- Saying "I'll use microservices" without explaining why
- Choosing a database because it's familiar, not because it fits the access pattern
- Ignoring NFRs (availability, consistency, latency) after the first minute
- Designing for today's scale only — not mentioning 10× growth
- Going silent and waiting to be guided through the problem
- Listing technologies instead of explaining the system

---

## Recommended Books

These are the books that compound your investment. Read in order.

### Tier 1 — Essential (Read These First)

**Designing Data-Intensive Applications** — Martin Kleppmann  
The single best book on distributed systems for practitioners. Chapters on replication, partitioning, transactions, and consistency models are directly tested in Staff-level interviews. Read this before any FAANG loop.

**System Design Interview (Vol. 1 & 2)** — Alex Xu  
The most interview-aligned books available. Volume 1 covers URL shortener through YouTube. Volume 2 covers payment systems, ad click aggregation, hotel booking. Use alongside this curriculum, not as a replacement.

### Tier 2 — Depth (Read After Your First Loop)

**Designing Distributed Systems** — Brendan Burns (O'Reilly — free)  
Short, practical. Container-native patterns: sidecars, ambassadors, adapters. Useful for Kubernetes/cloud-native design problems.

**Database Internals** — Alex Petrov  
Deep dive into B-trees, LSM-trees, WAL, distributed consensus. Essential reading if you get asked about storage engine internals at Principal level.

**The Site Reliability Engineering Book** — Google (free at sre.google/books)  
SRE perspective on reliability: error budgets, toil, monitoring, on-call. Useful for the "how do you monitor this?" phase of design interviews.

### Tier 3 — Reference

**Redis in Action** — Josiah Carlson — deep Redis patterns beyond basic caching  
**Kafka: The Definitive Guide** — Neha Narkhede — official, comprehensive  
**The Art of Capacity Planning** — Arun Kejariwal — napkin math at scale

---

## Mock Interview Resources

### Free Mock Interview Platforms

- **Pramp** (pramp.com) — peer mock interviews, system design available, free
- **interviewing.io** — anonymous mocks with engineers from top companies; paid but high signal
- **Exponent** (tryexponent.com) — structured system design mocks, AI + human reviewers

### How to Use Mock Interviews Effectively

1. **One 45-minute session every 3 days.** More frequent reduces quality; less frequent loses momentum.
2. **Record every session.** Watch yourself back — you'll spot patterns (going silent, jumping ahead) that your interviewer won't tell you about.
3. **Debrief within 2 hours.** Write 3 things you did well and 3 things to fix. File these notes; review before your next session.
4. **Vary the problem type.** Don't practice the same URL shortener 5 times. Rotate: storage system → messaging → analytics → auth → social → e-commerce.
5. **Find a partner at the same level.** Peer mocks with someone targeting the same role give better calibration than mocking with juniors.

### How to Self-Conduct a 45-Minute Mock

Use the `MockInterviewTimer` project from this repo:

```bash
cd 04-interview-simulation/builds/MockInterviewTimer
dotnet run
```

Set up your environment before starting:
- Blank whiteboard or Excalidraw open
- Timer visible
- No notes or external references

Scoring rubric for self-assessment:

| Criterion | Points |
|-----------|--------|
| Clarified 3+ requirements + 2+ NFRs | /10 |
| Completed napkin math (QPS + storage) | /10 |
| API design with 3+ endpoints | /10 |
| High-level architecture diagram | /10 |
| Data model sketched | /10 |
| Read path explained | /5 |
| Write path explained | /5 |
| 2+ failure scenarios discussed | /10 |
| 2+ bottlenecks + mitigations | /10 |
| Trade-offs articulated explicitly | /10 |
| **Total** | **/80** |

**Target: 64+/80 (80%) for Staff Engineer. 72+/80 for Principal.**

---

## Salary Negotiation After a Strong System Design Round

A strong system design round often determines your level — and your level determines your compensation band. Here is what to know.

### The Level Determines the Band

At FAANG, Staff/Principal is typically 1.5–2.5× the compensation of Senior. Getting the design round right is not just about the offer — it is about which offer.

### Negotiation Principles

**1. Never accept the first offer.**  
Initial offers are almost always below the midpoint of the band. Recruiters expect negotiation.

**2. Have competing offers.** Even one competing offer at a similar level changes the negotiation dynamic completely. Recruiters can approve exceptions when there is competing interest.

**3. Know the band.** Use levels.fyi for real reported comp data by company, level, and role. Know the P50 and P90 for your target level before the offer call.

**4. Negotiate total comp, not salary.** At Staff/Principal, RSUs are typically 50–70% of total comp. A 20% increase in the RSU grant has far more impact than a 10% salary bump.

**5. Use silence.** After making your counter, stop talking. Discomfort with silence leads candidates to walk back their own offers.

**6. Ask for level confirmation.** After the design round, ask the recruiter: "Based on the interviews, what level am I being evaluated for?" If the answer is Senior when you targeted Staff, ask what it would take to be re-leveled.

**7. Stock refresh cadence matters.** Some companies offer annual refreshes; others cliff at 1 year. Model the 4-year trajectory, not just year 1.

---

## Contributing Back to This Repository

This repository documented one engineer's journey from strong Senior to Staff-level system design confidence. If you found it valuable, pay it forward.

### Ways to Contribute

**Add a design problem.** Write a new design under `designs/` following the RANCS template. Problems most needed: video transcoding, collaborative editing, streaming geolocation.

**Add a build project.** A working .NET 8 implementation of a concept not yet covered: Raft consensus (simplified), CRDT merge, Bloom filter with false positive visualization.

**Improve existing content.** Found an error in the napkin math? A better approach in the auth design? Open a pull request with the fix and your reasoning.

**Add cheatsheets.** A one-page reference on Kafka configuration tuning, or PostgreSQL EXPLAIN plan reading, or Redis memory optimization.

**Translate.** If you are not a native English speaker and found this useful, consider translating key files for the community.

### Contribution Guidelines

See [CONTRIBUTING.md](../CONTRIBUTING.md) for:
- PR format requirements
- Content standards (must include RANCS structure for design problems)
- Build project requirements (must compile against .NET 8, must include a meaningful Program.cs demo)
- Review process (maintainer review within 7 days)

---

## A Final Note

System design mastery is not a destination — it is a habit. The engineers who consistently perform at Staff/Principal level in interviews are not the ones who memorized the most architectures. They are the ones who internalized a *thinking process* and practiced it until it became reflexive.

The RANCS framework, the napkin math instinct, the reflex to ask "what happens when this component fails?" — these are not tricks. They are the observable behaviors of engineers who have shipped large-scale systems and learned from their failures.

You built the artifacts. You practiced the process. Now go use it.

**Good luck. You are ready.**

---

*— Built with deliberate practice by Shri Krishna Ulithaya, 2026*  
*MIT License | Targeting Staff/Principal Engineer*
