# Day 43 — Interview Framework: RANCS Method

> **TLDR**
> RANCS (Requirements → Architecture → Numbers → Components → Scale) is a repeatable 45-minute framework that gives every system design interview a clear narrative arc. Internalise the time-box, rehearse the opening questions, and never skip a phase — interviewers penalise candidates who dive straight into drawing boxes.

---

## Key Concepts

### The RANCS Framework

RANCS is a five-phase interview protocol designed to impose structure on an open-ended prompt. Each phase has a purpose, a deliverable, and a hard time-box.

```
R — Requirements     (5–7 min)   Clarify scope, users, constraints
A — Architecture     (8–10 min)  Draw the high-level box diagram
N — Numbers          (5–7 min)   Back-of-envelope capacity estimates
C — Components       (12–15 min) Deep-dive chosen sub-systems
S — Scale            (5–7 min)   Identify bottlenecks, propose scaling tactics
```

Total target: **≤ 45 minutes** with 3–5 minutes reserved for interviewer questions.

---

### Phase R — Requirements

The goal is to convert a vague prompt ("design Twitter") into a bounded spec. You are NOT designing the system yet — you are narrowing the problem.

**Opening clarification questions checklist:**

| # | Question | Why it matters |
|---|----------|----------------|
| 1 | Who are the primary users? | Affects latency, UI, trust model |
| 2 | What is the expected scale? (DAU/MAU) | Drives every capacity estimate |
| 3 | Which features are in scope for today? | Prevents scope creep |
| 4 | Read-heavy or write-heavy? | Dictates storage and caching strategy |
| 5 | What are the SLA requirements? (latency, uptime) | Sets non-functional requirements |
| 6 | Any regulatory or compliance constraints? | PCI, HIPAA, GDPR affect design |
| 7 | Is this greenfield or migrating an existing system? | Legacy constraints matter |
| 8 | What is the team size / operational maturity? | Complexity must match ops capability |

Deliverable: a written or verbal requirement table (see Day 44 for detail).

---

### Phase A — Architecture

Draw the **5-component skeleton** before adding detail:

```
Clients → API Gateway → Services → Data Stores
                   ↘             ↗
                  CDN / Message Queue
```

Rules for the architecture phase:
- Use boxes and arrows; label every arrow with the protocol (REST, gRPC, Kafka topic).
- Identify the **single hardest sub-problem** and name it explicitly to the interviewer ("the hard part here is fan-out at 500K writes/s").
- Do NOT add every microservice. One or two services is fine — depth beats breadth at this phase.

---

### Phase N — Numbers

Run capacity estimates to validate your architecture choices. See Day 45 for full templates.

**Quick reference — things to memorise:**

| Constant | Value |
|----------|-------|
| L1 cache | 1 ns |
| Main RAM read | 100 ns |
| SSD random read | 16 μs |
| HDD seek | 10 ms |
| Cross-DC round trip | 0.5–1 ms |
| Internet (coast-to-coast) | ~150 ms |
| 1 GB/s disk throughput | 1 ms / MB |

---

### Phase C — Components

This is the **longest and highest-signal** phase. Pick one or two sub-systems and go deep.

**What depth looks like:**
- Describe the data model (schema, partition key, index).
- Walk through a write path step by step.
- Call out failure modes and mitigations.
- Mention an alternative approach and explain why you rejected it.

**What interviewers mark you down for:**
- Saying "we use a database" without naming engine, schema, or access patterns.
- Ignoring error handling ("it just retries").
- Vague consistency statements ("we use eventual consistency") without explaining what breaks if violated.

---

### Phase S — Scale

Return to the box diagram and ask: "where does this system fall over under 10× load?"

**Scaling checklist:**
- Read bottleneck → replica reads, CDN, cache layer (Redis).
- Write bottleneck → horizontal sharding, async writes via queue.
- Compute bottleneck → stateless workers behind auto-scaling group.
- Network bottleneck → reduce payload size, compression, edge PoPs.
- Storage bottleneck → tiered storage, archival to object store.

---

## Running the 45-Minute Interview

```
00:00 – 05:00   Requirement clarification (RANCS: R)
05:00 – 15:00   High-level architecture sketch (RANCS: A)
15:00 – 20:00   Capacity estimates (RANCS: N)
20:00 – 37:00   Component deep-dives (RANCS: C)
37:00 – 43:00   Scaling discussion (RANCS: S)
43:00 – 45:00   Interviewer questions / wrap-up
```

Set a mental timer. If you are still clarifying at minute 12, you are already late.

---

## Common Mistakes That Fail Candidates

| Mistake | Why it's fatal | Fix |
|---------|---------------|-----|
| Jumping straight to drawing | Shows inability to clarify ambiguity | Always spend ≥ 5 min on requirements |
| Designing the "perfect" system | Misses trade-offs, ignores constraints | State assumptions, show alternatives |
| Never estimating numbers | Interviewers need to see quantitative thinking | Run estimates even if rough |
| Going 40 min on one component | No breadth signal | Time-box each deep-dive to ≤ 8 min |
| Staying silent while thinking | Looks stuck | Narrate your thought process out loud |
| Accepting the first design | Looks inflexible | Propose then critique your own design |
| Forgetting failure modes | Junior signal | Always ask "what happens when X fails?" |

---

## What FAANG Interviewers Actually Look For

FAANG interviewers use a structured scorecard. The categories below map to real rubrics used at Google, Meta, Amazon, and Apple.

| Dimension | What "Strong Hire" looks like |
|-----------|-------------------------------|
| **Problem decomposition** | Breaks vague prompt into clear sub-problems within 5 min |
| **Technical knowledge** | Knows trade-offs between specific technologies, not just categories |
| **Scale intuition** | Numbers are in the right order of magnitude and drive decisions |
| **Communication** | Explains reasoning out loud; adapts when interviewer pushes back |
| **Proactive depth** | Raises failure modes before being asked |
| **Pragmatism** | Chooses boring technology over clever when appropriate |
| **Design evolution** | Starts simple, evolves under interviewer-introduced constraints |

> **Interviewer signal test:** If you remove the labels from your diagram, can the interviewer still understand the data flow? If not, your communication needs work.

---

## C# Context — Structuring a Design Session in Code

When an interview involves a code-along whiteboard (less common but possible), the RANCS pattern maps to class/interface design:

```csharp
// Phase R: define the contract (requirements as an interface)
public interface IUrlShortener
{
    string Shorten(string longUrl, string? customAlias = null);
    string Resolve(string shortCode);
    UrlStats GetStats(string shortCode);
}

// Phase A: sketch the top-level service composition
public class UrlShortenerService : IUrlShortener
{
    private readonly ICodeGenerator _codeGenerator;
    private readonly IUrlRepository  _repository;
    private readonly ICacheProvider  _cache;

    public UrlShortenerService(
        ICodeGenerator codeGenerator,
        IUrlRepository repository,
        ICacheProvider cache)
    {
        _codeGenerator = codeGenerator;
        _repository    = repository;
        _cache         = cache;
    }

    // Phase C: deep-dive one method
    public string Resolve(string shortCode)
    {
        // Cache-aside pattern
        if (_cache.TryGet(shortCode, out var cached))
            return cached;

        var url = _repository.FindByCode(shortCode)
                  ?? throw new NotFoundException(shortCode);

        _cache.Set(shortCode, url.LongUrl, TimeSpan.FromHours(24));
        return url.LongUrl;
    }
}
```

This mirrors RANCS: interface = Requirements, composition = Architecture, method body = Component deep-dive.

---

## Trade-offs

| Approach | Pros | Cons |
|----------|------|------|
| RANCS strict time-box | Guarantees all phases covered | Can feel mechanical if over-drilled |
| Free-form discussion | More natural conversation | Easy to spend 40 min on one sub-system |
| Breadth-first design | Impresses on coverage | Lacks depth signal |
| Depth-first design | Strong expertise signal | May miss architectural gaps |

---

## Cross-References

- Day 1: Latency constants and SLAs — memorise before any interview.
- Day 44: Requirements clarification mastery — Phase R in depth.
- Day 45: Estimation templates — Phase N in depth.
- Day 46: High-level design approach — Phase A in depth.
- Day 47: Deep dive strategies — Phase C in depth.
- Day 48: Trade-off articulation — Phase S communication patterns.

---

## Practice Questions

1. Using RANCS, outline your first 10 minutes for "design a ride-sharing app like Uber."
2. You are at minute 22 of a 45-minute interview and have not started capacity estimates. What do you do?
3. An interviewer says "don't worry about scale, just design the core." How do you adapt RANCS?
4. What are three signals that distinguish a Senior from a Staff-level system design response?
5. How do you communicate a design decision when you are genuinely uncertain which approach is better?

---

## Interview Checklist

- [ ] Recite the RANCS phases and time-boxes from memory before entering the room.
- [ ] Write requirements on the whiteboard before drawing a single box.
- [ ] Ask at least 5 clarifying questions and confirm understanding before proceeding.
- [ ] Label every arrow on your diagram with a protocol or mechanism.
- [ ] State the "hard part" explicitly within the first 15 minutes.
- [ ] Run capacity estimates even if the interviewer says scale is not the focus.
- [ ] Call out at least one trade-off per major component decision.
- [ ] Mention failure modes proactively — do not wait to be asked.
- [ ] Narrate out loud when transitioning between RANCS phases.
- [ ] Reserve 3 minutes at the end for the interviewer to ask follow-up questions.
- [ ] After the interview, score yourself on each of the 7 FAANG rubric dimensions.
