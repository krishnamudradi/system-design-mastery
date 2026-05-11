# 04 — Interview Simulation: Hands-On Builds

Five .NET 8 console projects that turn passive study into active practice. Each project mirrors a real interview skill: time management, estimation, knowledge recall, trade-off reasoning, and self-assessment.

---

## Project Overview

| # | Project | What You Build | Key Patterns Practiced |
|---|---------|---------------|----------------------|
| 1 | MockInterviewTimer | Console app with phases (Clarify / Design / Deep-Dive / QA), countdown timer per phase, stores session notes to JSON | `Console`, `System.Text.Json`, `TimeSpan`, `CancellationToken` |
| 2 | EstimationCalculator | CLI tool: input DAU, read/write ratio, data size → outputs QPS, storage/year, bandwidth | Math helpers, CLI args parsing, unit formatting |
| 3 | SystemDesignFlashcards | Flashcard quiz engine: loads cards from YAML, tracks score, spaced repetition scheduling | `YamlDotNet`, SM-2 algorithm, file persistence |
| 4 | TradeoffMatrix | Interactive trade-off comparison tool: pick two options, score on 6 axes, outputs weighted recommendation | Console UI, scoring engine, weighted average |
| 5 | InterviewScorecard | Structured rubric scorer: rate yourself on 8 dimensions, saves sessions to JSON, shows trend chart | JSON persistence, session analytics, ASCII chart |

---

## Project 1 — MockInterviewTimer

### What You Build

A console app that guides you through a timed mock interview. Each phase has a configurable countdown, a prompt for notes, and a beep/marker when time is up. After all phases, session notes are serialized to a JSON file.

### Prerequisites

- .NET 8 SDK (`dotnet --version` → `8.x.x`)
- Any terminal (Windows Terminal, iTerm2, bash)

### Scaffold

```bash
mkdir MockInterviewTimer && cd MockInterviewTimer
dotnet new console -n MockInterviewTimer --framework net8.0
cd MockInterviewTimer
```

### Key NuGet Packages

None required — uses only .NET 8 BCL (`System.Text.Json` is built-in).

### How to Run

```bash
dotnet run
# Or with a custom config:
dotnet run -- --question "Design a URL shortener" --clarify 5 --design 15 --deepdive 10 --qa 5
```

### Sample Output

```
╔════════════════════════════════════════╗
║    MOCK INTERVIEW TIMER  v1.0          ║
║    Question: Design a URL shortener    ║
╚════════════════════════════════════════╝

[PHASE 1 / 4] CLARIFY  ── 5:00 remaining
  Notes: > Who are the users? Expected scale? Read-heavy or write-heavy?

[PHASE 2 / 4] DESIGN   ── 15:00 remaining
  Notes: > LB → App servers → KV store (Redis) + Cassandra for persistence...

[PHASE 3 / 4] DEEP-DIVE ── 10:00 remaining
  Notes: > Hash collision strategy: Base62 encode(counter), Zookeeper for global counter...

[PHASE 4 / 4] Q&A      ── 5:00 remaining
  Notes: > Asked about read replicas, answered with Cassandra multi-region...

Session saved → sessions/2024-01-15_143022.json
```

### Key Implementation Concepts

```csharp
// Phase runner with CancellationToken for graceful abort
async Task RunPhaseAsync(string name, int minutes, CancellationToken ct)
{
    var end = DateTime.UtcNow.AddMinutes(minutes);
    while (DateTime.UtcNow < end && !ct.IsCancellationRequested)
    {
        var remaining = end - DateTime.UtcNow;
        Console.Write($"\r[{name}] {remaining:mm\\:ss} remaining  ");
        await Task.Delay(1000, ct);
    }
    Console.Beep(); // phase complete
}

// Serialize session to JSON
var session = new InterviewSession { Question = question, Phases = phases, Date = DateTime.UtcNow };
var json = JsonSerializer.Serialize(session, new JsonSerializerOptions { WriteIndented = true });
await File.WriteAllTextAsync($"sessions/{DateTime.UtcNow:yyyyMMdd_HHmmss}.json", json);
```

### Learning Objectives

- Manage async timer loops with `CancellationToken`
- Serialize complex objects with `System.Text.Json`
- Structure a console app with phases and state
- Practice time-boxing your interview answers

---

## Project 2 — EstimationCalculator

### What You Build

A CLI tool that takes system design inputs (DAU, read/write ratio, average object size) and outputs back-of-envelope numbers: QPS, peak QPS, storage/year, bandwidth, and cache memory estimate. Outputs a formatted report.

### Prerequisites

- .NET 8 SDK

### Scaffold

```bash
mkdir EstimationCalculator && cd EstimationCalculator
dotnet new console -n EstimationCalculator --framework net8.0
cd EstimationCalculator
```

### Key NuGet Packages

```bash
dotnet add package Spectre.Console --version 0.49.1   # optional: pretty tables
```

Or use plain `Console.WriteLine` — no external dependencies required.

### How to Run

```bash
dotnet run -- --dau 10000000 --read-ratio 9 --write-ratio 1 --object-size-kb 1 --peak-multiplier 3
```

### Sample Output

```
╔══════════════════════════════════════════════════════╗
║         BACK-OF-ENVELOPE ESTIMATION REPORT           ║
╠══════════════════════════════════════════════════════╣
║  Input Parameters                                    ║
║  ─────────────────────────────────────────────────── ║
║  Daily Active Users (DAU):     10,000,000            ║
║  Requests per user/day:        10                    ║
║  Read / Write ratio:           90% / 10%             ║
║  Average object size:          1 KB                  ║
║  Peak multiplier:              3x                    ║
╠══════════════════════════════════════════════════════╣
║  Results                                             ║
║  ─────────────────────────────────────────────────── ║
║  Total requests/day:           100,000,000           ║
║  Average QPS:                  1,157 req/s           ║
║  Peak QPS:                     3,472 req/s           ║
║  Write QPS:                    347 req/s             ║
║  Read QPS:                     3,125 req/s           ║
║  Storage/year:                 3.65 TB               ║
║  Read bandwidth:               3.1 MB/s              ║
║  Write bandwidth:              347 KB/s              ║
║  Cache size (20% hot data):    730 GB                ║
╚══════════════════════════════════════════════════════╝
```

### Key Implementation Concepts

```csharp
// Estimation engine
public record EstimationResult(
    long TotalRequestsPerDay,
    double AverageQps,
    double PeakQps,
    double WriteQps,
    double ReadQps,
    double StoragePerYearBytes,
    double ReadBandwidthBytesPerSec,
    double WriteBandwidthBytesPerSec,
    double CacheSizeBytes
);

public static EstimationResult Calculate(EstimationInput input)
{
    double requestsPerDay = input.Dau * input.RequestsPerUserPerDay;
    double avgQps = requestsPerDay / 86_400;
    double peakQps = avgQps * input.PeakMultiplier;
    double writeQps = peakQps * (input.WriteRatio / 100.0);
    double readQps  = peakQps * (input.ReadRatio  / 100.0);
    double storagePerYear = writeQps * 86_400 * 365 * input.ObjectSizeBytes;
    // ...
}

// Formatting helpers
static string FormatBytes(double bytes) => bytes switch
{
    >= 1e12 => $"{bytes / 1e12:F2} TB",
    >= 1e9  => $"{bytes / 1e9:F2} GB",
    >= 1e6  => $"{bytes / 1e6:F2} MB",
    _       => $"{bytes / 1e3:F2} KB"
};
```

### Learning Objectives

- Translate DAU → QPS → storage using standard formulas
- Build a reusable estimation engine you can run in any interview
- Practice formatting and presenting numbers clearly
- Understand peak vs average traffic multipliers

---

## Project 3 — SystemDesignFlashcards

### What You Build

A flashcard quiz engine that loads cards from a YAML file, quizzes you in spaced-repetition order (SM-2 algorithm), tracks your score per card across sessions, and tells you which cards to review next.

### Prerequisites

- .NET 8 SDK
- Basic understanding of YAML format

### Scaffold

```bash
mkdir SystemDesignFlashcards && cd SystemDesignFlashcards
dotnet new console -n SystemDesignFlashcards --framework net8.0
cd SystemDesignFlashcards
dotnet add package YamlDotNet --version 15.1.2
```

### Key NuGet Packages

```bash
dotnet add package YamlDotNet --version 15.1.2
```

### How to Run

```bash
dotnet run                          # quiz due cards
dotnet run -- --all                 # quiz all cards regardless of due date
dotnet run -- --topic caching       # filter by topic
dotnet run -- --add                 # interactive card creator
```

### Sample `cards.yaml`

```yaml
cards:
  - id: cache-001
    topic: caching
    question: "What is cache stampede and how do you prevent it?"
    answer: |
      Cache stampede occurs when a cached value expires and many concurrent
      requests simultaneously hit the database.
      Prevention: mutex/lock on first miss, probabilistic early expiry,
      stale-while-revalidate, background refresh.
    tags: [caching, reliability, redis]

  - id: db-001
    topic: databases
    question: "Explain the CAP theorem."
    answer: |
      A distributed system can guarantee at most 2 of:
      Consistency (every read sees the latest write),
      Availability (every request gets a response),
      Partition tolerance (system works despite network splits).
      In practice: CP (Zookeeper, HBase) or AP (Cassandra, DynamoDB).
    tags: [databases, distributed-systems]
```

### Sample Output

```
══════════════════════════════════════════
  SYSTEM DESIGN FLASHCARDS  (12 due today)
══════════════════════════════════════════

Card 1 / 12  [caching]
━━━━━━━━━━━━━━━━━━━━━━
Q: What is cache stampede and how do you prevent it?

  Press ENTER to reveal answer...

A: Cache stampede occurs when a cached value expires and many concurrent
   requests simultaneously hit the database.
   Prevention: mutex/lock on first miss, probabilistic early expiry,
   stale-while-revalidate, background refresh.

How well did you know this? (0=Forgot  1=Hard  2=Good  3=Easy): 2

  Next review: in 4 days

Progress: ████████░░░░░░░░ 1/12  Score: 2.0 avg
```

### Key Implementation Concepts

```csharp
// SM-2 spaced repetition
public static (int NewInterval, double NewEaseFactor) Sm2(int quality, int repetitions,
    double easeFactor, int interval)
{
    if (quality < 2) { return (1, Math.Max(1.3, easeFactor - 0.2)); }
    var newEf = easeFactor + (0.1 - (5 - quality) * (0.08 + (5 - quality) * 0.02));
    var newInterval = repetitions == 0 ? 1 : repetitions == 1 ? 6 : (int)(interval * newEf);
    return (newInterval, Math.Max(1.3, newEf));
}

// YAML loading
var deserializer = new DeserializerBuilder()
    .WithNamingConvention(CamelCaseNamingConvention.Instance)
    .Build();
var deck = deserializer.Deserialize<CardDeck>(yamlContent);
```

### Learning Objectives

- Implement the SM-2 spaced repetition algorithm from scratch
- Parse structured YAML with `YamlDotNet`
- Persist state across sessions with JSON
- Build a content-driven CLI application

---

## Project 4 — TradeoffMatrix

### What You Build

An interactive console tool where you name two design options, score each on 6 configurable axes (e.g., Scalability, Consistency, Cost, Complexity, Latency, Operability), assign weights per axis, and receive a weighted recommendation with a visual comparison matrix.

### Prerequisites

- .NET 8 SDK

### Scaffold

```bash
mkdir TradeoffMatrix && cd TradeoffMatrix
dotnet new console -n TradeoffMatrix --framework net8.0
cd TradeoffMatrix
dotnet add package Spectre.Console --version 0.49.1
```

### Key NuGet Packages

```bash
dotnet add package Spectre.Console --version 0.49.1   # rich console tables + prompts
```

Or build without it using `Console.Write` — core logic has no external dependency.

### How to Run

```bash
dotnet run
# Follow interactive prompts to name options, set weights, score each axis
dotnet run -- --export comparison_2024-01-15.json   # save result to JSON
```

### Sample Output

```
╔════════════════════════════════════════════════════════════╗
║              TRADE-OFF MATRIX COMPARISON                   ║
╠════════════╦══════════╦═════════╦═════════╦═══════════════╣
║ Axis       ║ Weight   ║ Kafka   ║  SQS    ║ Winner        ║
╠════════════╬══════════╬═════════╬═════════╬═══════════════╣
║ Scalability║   30%    ║  9/10   ║  7/10   ║ Kafka  (+0.60)║
║ Consistency║   20%    ║  7/10   ║  8/10   ║ SQS    (+0.20)║
║ Cost       ║   15%    ║  4/10   ║  9/10   ║ SQS    (+0.75)║
║ Complexity ║   15%    ║  3/10   ║  8/10   ║ SQS    (+0.75)║
║ Latency    ║   10%    ║  9/10   ║  6/10   ║ Kafka  (+0.30)║
║ Operability║   10%    ║  3/10   ║  9/10   ║ SQS    (+0.60)║
╠════════════╬══════════╬═════════╬═════════╬═══════════════╣
║ TOTAL SCORE║  100%    ║  6.25   ║  7.80   ║               ║
╠════════════╩══════════╩═════════╩═════════╬═══════════════╣
║  RECOMMENDATION: SQS  (margin: +1.55/10)  ║               ║
╚═══════════════════════════════════════════╩═══════════════╝

Key insight: Kafka wins on Scalability and Latency, but SQS's lower
             complexity and zero-ops overhead outweigh at this scale.
```

### Key Implementation Concepts

```csharp
public record Axis(string Name, double Weight);
public record Score(string OptionName, Dictionary<string, int> AxisScores);

public static double WeightedScore(Score score, IEnumerable<Axis> axes)
    => axes.Sum(a => score.AxisScores[a.Name] * a.Weight);

// Weights validation
if (Math.Abs(axes.Sum(a => a.Weight) - 1.0) > 0.001)
    throw new InvalidOperationException("Weights must sum to 1.0");
```

### Learning Objectives

- Practice the structured trade-off reasoning interviewers look for
- Build intuition for weighting decisions under different constraints
- Implement a scoring engine with configurable weights
- Export and review past comparisons to build a personal decision library

---

## Project 5 — InterviewScorecard

### What You Build

A structured self-assessment tool that scores your mock interview performance on 8 dimensions (Problem Clarification, High-Level Design, Component Deep-Dive, Scalability, Data Model, API Design, Non-Functional Requirements, Communication). Persists sessions to JSON and renders a trend chart across the last N sessions in the terminal.

### Prerequisites

- .NET 8 SDK

### Scaffold

```bash
mkdir InterviewScorecard && cd InterviewScorecard
dotnet new console -n InterviewScorecard --framework net8.0
cd InterviewScorecard
```

### Key NuGet Packages

None required — uses only `System.Text.Json` (built-in to .NET 8).

```bash
# Optional: richer charts
dotnet add package Spectre.Console --version 0.49.1
```

### How to Run

```bash
dotnet run                          # start a new scoring session
dotnet run -- --history             # show trend for last 10 sessions
dotnet run -- --history --sessions 20
dotnet run -- --export report.json  # export all sessions
```

### Sample Output — Scoring Session

```
╔════════════════════════════════════════════════════╗
║   INTERVIEW SCORECARD  — 2024-01-15                ║
║   Question: Design Twitter's home timeline         ║
╚════════════════════════════════════════════════════╝

Rate yourself 1–5 for each dimension (1=Poor, 3=Acceptable, 5=Excellent):

 [1] Problem Clarification    (Did you ask good scoping questions?): 4
 [2] High-Level Design        (Was your overall architecture sound?): 3
 [3] Component Deep-Dive      (Did you go deep on key components?): 4
 [4] Scalability              (Did you address scale proactively?): 3
 [5] Data Model               (Was your schema/data model solid?): 3
 [6] API Design               (Were your APIs well-thought-out?): 4
 [7] Non-Functional Req.      (Reliability, latency, consistency?): 2
 [8] Communication            (Were you clear and structured?): 4

  Overall Score: 3.4 / 5.0  ████████████████░░░░  (68%)
  Weakest area: Non-Functional Requirements (2/5) ← focus here next session

Session saved → scorecards/2024-01-15_143022.json
```

### Sample Output — Trend History

```
SCORE TREND — Last 8 Sessions
5 │                              ●
4 │           ●       ●   ●─────╯
3 │   ●───●───╯   ●───╯
2 │───╯
1 │
  └───────────────────────────────▶ sessions (oldest → newest)
    Jan01 Jan04 Jan06 Jan08 Jan10 Jan12 Jan14 Jan15

Dimension Averages (all sessions):
  Problem Clarification  ████████████████████ 4.1
  High-Level Design      ████████████████░░░░ 3.8
  Component Deep-Dive    ██████████████░░░░░░ 3.5
  Scalability            ████████████░░░░░░░░ 3.0  ← focus area
  Data Model             ████████████░░░░░░░░ 3.0  ← focus area
  API Design             ████████████████░░░░ 3.8
  Non-Functional Req.    ██████████░░░░░░░░░░ 2.5  ← weakest
  Communication          ██████████████████░░ 4.0
```

### Key Implementation Concepts

```csharp
public record ScorecardSession(
    DateTime Date,
    string Question,
    Dictionary<string, int> DimensionScores,
    string Notes
)
{
    public double Overall => DimensionScores.Values.Average();
}

// Persist
var sessions = LoadSessions("scorecards/");
sessions.Add(currentSession);
await File.WriteAllTextAsync(
    $"scorecards/{DateTime.UtcNow:yyyyMMdd_HHmmss}.json",
    JsonSerializer.Serialize(currentSession, new JsonSerializerOptions { WriteIndented = true })
);

// ASCII trend chart
static string RenderBar(double score, int maxWidth = 20)
    => new string('█', (int)(score / 5.0 * maxWidth))
     + new string('░', maxWidth - (int)(score / 5.0 * maxWidth));
```

### Learning Objectives

- Design a JSON persistence layer for time-series session data
- Implement trend analytics over a collection of records
- Render simple ASCII charts without a chart library
- Build the habit of structured self-assessment after every mock interview

---

## How to Use This Module

### Daily Routine

```
Morning (Theory)
  Read 1 system design case study or chapter
  Review the relevant cheatsheet (caching.md, databases.md, etc.)
  Add 3–5 new cards to SystemDesignFlashcards YAML
  Quiz due cards via SystemDesignFlashcards (15–20 min)

Afternoon (Build)
  Work on the day's assigned project (see schedule below)
  Run EstimationCalculator against the case study's scale numbers
  Build a TradeoffMatrix for one design decision in the case study

End of Week (Mock Interview)
  Set up MockInterviewTimer for a fresh question
  Run through all 4 phases without notes
  Score yourself with InterviewScorecard immediately after
  Review the scorecard trend — identify your weakest dimension
  Spend 20 min deep-diving on that dimension before next week
```

### Suggested 2-Week Build Schedule

| Day | Activity |
|-----|---------|
| 1–2 | Build Project 1 — MockInterviewTimer |
| 3–4 | Build Project 2 — EstimationCalculator |
| 5–6 | Build Project 3 — SystemDesignFlashcards |
| 7 | Mock interview using timer + scorecard (use existing builds) |
| 8–9 | Build Project 4 — TradeoffMatrix |
| 10–11 | Build Project 5 — InterviewScorecard |
| 12–13 | Integrate: run a full mock with all 5 tools end-to-end |
| 14 | Full mock interview day — simulate real interview conditions |

### Tips for Maximum Benefit

1. **Do not copy-paste** — type every line yourself; the muscle memory is part of the learning.
2. **Extend the projects** — add features that matter to you (Slack notifications, CSV export, custom axes).
3. **Run a real mock weekly** — use MockInterviewTimer with a real question from Glassdoor/LeetCode Discuss.
4. **Review scorecard trends honestly** — the dimension that consistently scores lowest is where to focus, not where you are already comfortable.
5. **Add your own flashcards** — the quality of your cards determines the quality of your review; write answers in your own words.
