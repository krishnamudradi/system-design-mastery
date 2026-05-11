# Day 44 — Requirements Clarification Mastery

> **TLDR**
> Great system design starts before a single box is drawn. Mastering requirements clarification separates candidates who "build the right system wrong" from those who align early and design efficiently. This day covers functional vs non-functional requirements, the 10 questions to always ask, scope-narrowing techniques, and the red flags that silently fail candidates.

---

## Key Concepts

### Functional vs Non-Functional Requirements

Every system design interview response is judged against two requirement categories. Conflating them is a common junior signal.

| Type | Definition | Examples |
|------|-----------|---------|
| **Functional** | What the system does — its observable behaviours | "Users can post tweets", "Payments complete in < 3s" |
| **Non-functional** | How the system performs — quality attributes | "99.99% uptime", "P99 latency < 200ms", "GDPR compliant" |

**The mistake:** candidates jump to "what it does" and forget to ask "how well it must do it." Non-functional requirements directly drive architecture choices:
- Strict latency SLO → cache layer required.
- 99.99% uptime → active-active multi-region.
- Data residency (GDPR) → region-locked storage.

---

### The 10 Questions to Always Ask

Memorise this list. In a real interview you will not ask all 10 — pick the 4–6 most relevant for the prompt — but knowing all 10 means you never miss a critical constraint.

| # | Question | Category | Why it matters |
|---|----------|----------|---------------|
| 1 | Who are the primary users and what do they want to accomplish? | Functional | Shapes the API surface and UI |
| 2 | What is the expected number of daily active users (DAU)? | NFR / Scale | Every capacity estimate flows from this |
| 3 | Which features are in scope for this session? | Functional | Prevents designing an entire product in 45 min |
| 4 | What is the read-to-write ratio? | NFR / Performance | Drives caching and replication strategy |
| 5 | What are the latency requirements? (P99 target) | NFR / Performance | Determines synchronous vs async paths |
| 6 | What are the availability and durability requirements? | NFR / Reliability | Drives replication factor, backup strategy |
| 7 | Are there regulatory or compliance constraints? | NFR / Compliance | PCI DSS, HIPAA, GDPR change data handling entirely |
| 8 | Is consistency eventual or strong? What breaks if stale data is served? | NFR / Consistency | CAP theorem choice (see Day 5) |
| 9 | What is the expected data retention period? | NFR / Storage | Hot/warm/cold tiering decisions |
| 10 | Is this a new system or a migration from an existing one? | Context | Legacy constraints, brownfield complexity |

---

### How to Handle Vague Prompts

Vague prompt: **"Design Twitter."**

This is intentionally broad. The interviewer wants to see how you decompose ambiguity.

**Step 1 — Identify the core user journeys:**
```
1. Post a tweet (write path)
2. View timeline (read path — home feed)
3. Follow/unfollow users (social graph)
4. Search tweets (full-text search)
5. Notifications (fan-out)
```

**Step 2 — Pick one or two journeys for today:**
Say: "For this session I'd like to focus on the write path for posting tweets and the home-feed read path, since those have the most interesting scaling challenges. Does that work for you?"

**Step 3 — Acknowledge what you are deferring:**
"I'll note search and notifications as out-of-scope but I can discuss them briefly at the end if time permits."

This narrows a $10B product to a tractable 45-minute problem.

---

### Scope-Narrowing Techniques

| Technique | Example application |
|-----------|-------------------|
| **Feature slicing** | "Only the core CRUD operations, not analytics" |
| **User type reduction** | "Only end-users, not admin/internal tools" |
| **Geography scoping** | "Single-region US deployment for now" |
| **Scale banding** | "10M DAU — not the eventual 1B scale" |
| **Consistency downgrade** | "Eventual consistency is acceptable for like counts" |
| **MVP framing** | "Phase 1: no real-time features, polling is fine" |

Each narrowing decision must be stated explicitly and written down (on the whiteboard or verbally confirmed). Never silently narrow scope — interviewers interpret silence as ignorance.

---

### Writing a Clean Requirement Table

After clarification, produce this table before drawing any diagram. It signals structured thinking.

```
┌─────────────────────────────────────────────────────────────────┐
│ REQUIREMENT TABLE — Design URL Shortener                        │
├──────────────────┬──────────────────────────────────────────────┤
│ Functional       │                                              │
│  POST /shorten   │ Accept long URL, return short code (≤7 char) │
│  GET  /{code}    │ Redirect to long URL within 10ms             │
│  GET  /stats     │ Click count per short URL                    │
├──────────────────┼──────────────────────────────────────────────┤
│ Non-Functional   │                                              │
│  Scale           │ 100M DAU, 1K writes/s, 100K reads/s          │
│  Latency         │ Redirect P99 < 10ms                          │
│  Availability    │ 99.99% (< 52 min/year downtime)              │
│  Durability      │ No URL loss (at-least-once write guarantee)   │
│  Consistency     │ Eventual OK for click stats; strong for URLs  │
├──────────────────┼──────────────────────────────────────────────┤
│ Out of Scope     │ Custom domains, A/B testing, user accounts   │
└──────────────────┴──────────────────────────────────────────────┘
```

---

### Red Flags That Fail Candidates

#### Red Flag 1: Over-specifying too early

**Symptom:** "I'll use PostgreSQL 15 with a B-tree index on the url column, sharded by hash of the short code with a consistent hashing ring of 16 nodes…" — said at minute 3.

**Why it fails:** You have not yet established what the scale is, what the latency target is, or whether strong consistency is even required. The interviewer sees someone who reaches for a specific tool without understanding the problem.

**Fix:** All technology choices come *after* the requirement table is complete.

---

#### Red Flag 2: Under-clarifying and wasting 30 minutes

**Symptom:** "I'll design Twitter. So… Twitter has tweets, users, followers… let me draw this DB schema…" — said at minute 1 without asking a single question.

**Why it fails:** The candidate spends 20 minutes designing the wrong scope at the wrong scale. When the interviewer reveals "we want to focus on the notification fan-out problem," the entire design must restart.

**Fix:** Spend 5–7 minutes on clarification. It saves 20 minutes of rework.

---

#### Red Flag 3: Not writing requirements down

**Symptom:** All clarifications happen verbally and are not captured anywhere.

**Why it fails:** You will contradict your earlier assumptions later in the interview. The interviewer cannot score you on requirement coverage.

**Fix:** Write the requirement table on the whiteboard. Reference it when justifying design choices. ("We need P99 < 10ms — that's why I'm adding a Redis cache here.")

---

#### Red Flag 4: Only asking functional questions

**Symptom:** "What should users be able to do?" (asked 5 times in different ways) but never asking about latency, uptime, consistency, or compliance.

**Why it fails:** Non-functional requirements are where the interesting trade-offs live. A system with 99.9% vs 99.999% uptime requirement has fundamentally different architectures.

---

## C# Context — Requirements as Contracts

In a .NET codebase, requirements map directly to interface contracts and validation attributes. Showing this fluency in an interview signals you think in terms of formal contracts, not informal descriptions.

```csharp
/// <summary>
/// Functional requirement: shorten a URL and resolve it back.
/// Non-functional: Resolve must complete in under 10ms at P99.
/// </summary>
public interface IUrlShortenerService
{
    /// <param name="longUrl">Must be a valid absolute URI.</param>
    /// <param name="customAlias">Optional. 3–16 alphanumeric chars.</param>
    /// <returns>The generated short code (≤7 chars).</returns>
    Task<string> ShortenAsync(string longUrl, string? customAlias = null,
                               CancellationToken ct = default);

    /// <summary>
    /// Must resolve within P99 10ms SLO.
    /// Returns null if code is expired or does not exist.
    /// </summary>
    Task<string?> ResolveAsync(string shortCode,
                                CancellationToken ct = default);
}

// Non-functional: input validation (prevents garbage-in architecture drift)
public record ShortenRequest
{
    [Required, Url]
    public string LongUrl { get; init; } = string.Empty;

    [RegularExpression(@"^[A-Za-z0-9\-_]{3,16}$",
        ErrorMessage = "Alias must be 3–16 alphanumeric characters.")]
    public string? CustomAlias { get; init; }
}
```

---

## Requirement Clarification by System Type

Different system archetypes have predictable requirement patterns. Know these before your interview.

| System type | Must-ask NFRs |
|-------------|--------------|
| Social feed | Fan-out strategy, timeline freshness (how stale is OK?) |
| Payment system | Idempotency, consistency (double-spend), PCI DSS |
| Search engine | Query latency P99, index freshness lag, ranking quality |
| File storage | Durability (11 nines?), dedup, max file size, versioning |
| Real-time messaging | Message ordering, delivery guarantees (at-least-once?) |
| Recommendation engine | Staleness tolerance, cold-start problem, A/B support |
| Notification service | Delivery SLA, channel priority, unsubscribe compliance |

---

## Trade-offs

| Approach | Pros | Cons |
|----------|------|------|
| Spend 10 min on requirements | Near-zero rework risk | Less time for deep-dive |
| Spend 3 min on requirements | More design time | High rework risk if wrong scope |
| Written requirement table | Clear reference point throughout | Takes 2 extra minutes |
| Verbal-only requirements | Faster | Forgotten or contradicted later |

---

## Cross-References

- Day 1: SLAs, SLOs, SLIs — directly feed your non-functional requirements.
- Day 5: CAP theorem — consistency requirement drives this choice.
- Day 43: RANCS framework — requirements is Phase R.
- Day 45: Estimation templates — numbers derived from DAU/MAU gathered here.

---

## Practice Questions

1. You are asked to "design Instagram." Write out the full clarification questions you would ask in the first 5 minutes.
2. Convert the following vague statement into a clean requirement table: "Users should be able to upload and share videos."
3. An interviewer says "just assume large scale, don't worry about specifics." How do you proceed?
4. What is the minimum viable requirement table for a ride-sharing system?
5. A candidate asks 12 clarifying questions over 15 minutes. What is the problem, and how would you advise them?

---

## Interview Checklist

- [ ] Ask at least 5 clarifying questions before drawing anything.
- [ ] Separate functional requirements (what) from non-functional (how well).
- [ ] Always ask about scale (DAU), latency target, and availability SLA.
- [ ] Explicitly name features that are out of scope and confirm with the interviewer.
- [ ] Write the requirement table on the whiteboard and reference it throughout.
- [ ] Ask about regulatory/compliance constraints — interviewers reward this.
- [ ] Confirm read-to-write ratio before choosing caching or replication strategy.
- [ ] Ask about consistency expectations — "what breaks if a user sees stale data for 1 second?"
- [ ] State technology choices only after the requirement table is complete.
- [ ] Keep clarification to 5–7 minutes — do not let it consume 15+ minutes.
- [ ] End the clarification phase with "Let me summarise what I heard…" and confirm.
