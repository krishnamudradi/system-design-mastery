# Top 10 System Design Rejection Reasons

> Understand why strong engineers get rejected. Fix these before your interviews.

## The 10 Reasons

### 1. Jumped Into Design Without Clarifying Requirements

**What interviewers observe:** Candidate immediately starts drawing boxes within 30 seconds.

**Why it matters:** Staff engineers clarify before building. This behavior signals you build the wrong thing quickly.

**Fix:** Always open with *"Before I jump in, can I take a few minutes to clarify requirements?"* Spend 3–5 minutes. Ask 3–5 targeted questions.

---

### 2. No Napkin Math

**What interviewers observe:** Architecture proposed without any scale reasoning.

**Why it matters:** A system for 1K QPS looks very different from one for 1M QPS. No math = no signal you understand scale.

**Fix:** Always compute QPS, storage, and bandwidth. Use: `QPS = DAU × req/user / 86400`, `Peak = QPS × 3`. Then name an implication: *"At 50K QPS, we'll need DB sharding."*

---

### 3. One-Size-Fits-All Database

**What interviewers observe:** "I'll use MySQL" or "I'll use MongoDB" for every problem without justification.

**Why it matters:** Database selection is a core skill. Choosing the wrong DB signals shallow knowledge.

**Fix:** Match database to access pattern:
- Time-series → Cassandra/InfluxDB
- Full-text search → Elasticsearch
- ACID transactions → PostgreSQL
- Flexible schema → MongoDB
- Graph traversal → Neo4j

---

### 4. Ignored Failure Scenarios

**What interviewers observe:** Design has no SPOFs identified, no retry logic, no timeouts, no circuit breakers.

**Why it matters:** Production systems fail. Staff engineers design for failure, not just the happy path.

**Fix:** In the Scale phase, explicitly ask *"What happens if the cache goes down?"* Then answer it. Mention: retries with exponential backoff, circuit breakers, dead-letter queues, health checks.

---

### 5. No Trade-off Articulation

**What interviewers observe:** Candidate lists technologies without saying *why* or *what they gave up*.

**Why it matters:** Every design has trade-offs. Not naming them suggests you don't understand them.

**Fix:** For every major choice, say: *"I'm choosing Cassandra over PostgreSQL because we need write throughput at scale. The trade-off is we lose JOIN support — but our access pattern is simple key-value lookups so that's acceptable."*

---

### 6. Didn't Drive the Conversation

**What interviewers observe:** Candidate pauses, waits to be asked questions, loses time.

**Why it matters:** Staff/Principal engineers lead. If you need prompting in an interview, you'll need prompting on the job.

**Fix:** Use the RANCS framework as a script. After each phase, announce the next: *"Now let me look at the API contract."* Use a timer. Don't wait for permission.

---

### 7. Handwavy Consistency Claims

**What interviewers observe:** "I'll use eventual consistency" with no explanation of what that means for users.

**Why it matters:** Consistency has user-visible implications. Hand-waving it signals you don't understand distributed systems.

**Fix:** When you say "eventual consistency," explain: *"This means a user might not see their own post for up to 2 seconds. We can mitigate this with read-your-writes consistency for the author's own session."*

---

### 8. No API Design

**What interviewers observe:** Candidate skips from requirements straight to architecture boxes.

**Why it matters:** API is the contract. Defining it forces clear thinking about what the system actually does.

**Fix:** Always sketch 3–5 endpoints. Include request/response shapes. Mention pagination for list endpoints. It takes 2–3 minutes and pays dividends throughout the interview.

---

### 9. Forgot NFRs

**What interviewers observe:** Design optimized for functional requirements only. No discussion of availability, latency, throughput, consistency.

**Why it matters:** NFRs drive architectural choices. Ignoring them produces toy designs.

**Fix:** In the Requirements phase, explicitly list NFRs and get confirmation: *"I'm assuming 99.9% availability, P99 reads under 100ms. Does that match?"*

---

### 10. No Scaling Plan

**What interviewers observe:** Design works at 100 QPS but breaks at 10K QPS.

**Why it matters:** FAANG operates at massive scale. Designs that can't grow are immediately rejected.

**Fix:** In the Scale phase, explicitly discuss horizontal scaling: stateless services behind load balancers, DB sharding strategy, cache tiers, async processing. Ask *"If DAU grows 10×, what breaks first?"*

---

## Post-Design Self-Assessment Checklist

After every practice session, score yourself:

| Criterion | Score (0–2) |
|-----------|-------------|
| Asked 3+ clarifying questions | /2 |
| Listed NFRs explicitly | /2 |
| Computed QPS + storage | /2 |
| Defined API endpoints | /2 |
| Drew labeled architecture diagram | /2 |
| Walked through write path | /2 |
| Walked through read path | /2 |
| Named at least 2 trade-offs | /2 |
| Identified SPOFs and mitigations | /2 |
| Drove the conversation without prompting | /2 |
| **Total** | **/20** |

Target: 18+/20 before scheduling mock interviews.
