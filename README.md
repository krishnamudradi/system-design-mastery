# System Design Mastery — 60-Day FAANG Prep

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
[![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com)
[![Progress](https://img.shields.io/badge/Progress-Day%200%2F60-0ea5e9)](https://github.com)
[![Target](https://img.shields.io/badge/Target-FAANG%20Staff%20%2F%20Principal-dc2626)](https://github.com)

> **60-day structured program to crack Staff/Principal Engineer system design interviews at FAANG+**
>
> Built by **Shri Krishna Ulithaya** — MTS · 10+ years .NET/C# · Targeting Staff/Principal Engineer

---

## Table of Contents

1. [About](#about)
2. [RANCS Framework](#rancs-framework)
3. [Napkin Math Reference](#napkin-math-reference)
4. [NFR Checklist](#nfr-checklist)
5. [Tech Selection Guide](#tech-selection-guide)
6. [Top 10 Rejection Reasons](#top-10-rejection-reasons)
7. [60-Day Plan](#60-day-plan)
8. [Build Projects](#build-projects)
9. [Design Problems](#design-problems)
10. [Behavioral Prep](#behavioral-prep)
11. [Repo Structure](#repo-structure)
12. [Quick Start](#quick-start)

---

## About

**Shri Krishna Ulithaya** · Member of Technical Staff (MTS)
10+ years building enterprise .NET/C#/SQL Server systems — distributed systems migration, SQL Server performance tuning, team leadership.

This repo is the structured path from solid senior engineer → Staff/Principal-level system design. It combines the **RANCS Framework** (a 45-minute interview structure), 60 days of deliberate practice, 13 working .NET 8 build projects, 14 fully-worked design problems, and a complete mock-interview simulation track.

Most prep resources teach *concepts*. This teaches *structured thinking under pressure*.

---

## RANCS Framework

The 45-minute interview broken into five disciplined phases. **Never skip ahead.**

| Phase | Budget | What You Produce |
|-------|--------|-----------------|
| **R** — Requirements | 3–5 min | Functional list (5–8 items) · NFRs: latency / scale / SLA / consistency |
| **A** — API Design | 2–3 min | REST or gRPC endpoints · request/response shapes · idempotency keys |
| **N** — Napkin Math | 3–5 min | Write QPS · Read QPS · Storage/year · Bandwidth · key insight from numbers |
| **C** — Core Design | 10–15 min | High-level diagram · data model · read/write path · deepest component |
| **S** — Scale & Harden | 5–8 min | Sharding · caching · replication · SPOF · failure modes · trade-offs |

> **Rule:** Do not touch the whiteboard until you've finished **R**. Interviewers immediately penalise engineers who design before scoping.

---

## Napkin Math Reference

### Latency Numbers Every Engineer Must Know

| Operation | Latency | Mental model |
|-----------|---------|--------------|
| L1 cache reference | 1 ns | Fastest possible |
| L2 cache reference | 4 ns | Still on-chip |
| RAM access | 100 ns | ×100 vs L1 |
| SSD sequential read | 16 µs | ×16,000 vs RAM |
| HDD sequential read | 2 ms | ×2,000,000 vs RAM |
| Same-DC network round trip | 500 µs | Fast but not free |
| Cross-continent round trip | 150 ms | Human-perceptible |

### Scale Numbers

| Metric | Value |
|--------|-------|
| Seconds per day | 86,400 (round to 100K) |
| 1M requests/day | ≈ 12 QPS |
| 100M requests/day | ≈ 1,200 QPS |
| 1B requests/day | ≈ 12,000 QPS |
| Redis throughput | ≈ 100K ops/sec |
| Kafka throughput | ≈ 100K msgs/sec per partition group |
| PostgreSQL writes | ≈ 10K QPS (single primary) |
| MySQL reads (indexed) | ≈ 50K QPS |

### Key Formulas

```
Write QPS     = (DAU × writes/day) / 86,400
Read QPS      = (DAU × reads/day)  / 86,400
Peak QPS      = avg QPS × 3
Storage/year  = writes/day × avg_size_bytes × 365
Bandwidth     = QPS × avg_response_size_bytes
Cache memory  = hot_record_count × record_size   (20% of data → 80% of traffic)
```

### Common System Benchmarks

| System | DAU | Write QPS | Storage/day |
|--------|-----|-----------|-------------|
| Twitter / X | 200M | ~7K | ~100 GB |
| WhatsApp | 2B | ~30K | ~50 TB |
| URL Shortener | 100M | ~1.2K | ~10 GB |
| YouTube | 800M | ~1K uploads | ~2 PB |
| Instagram | 500M | ~6K | ~730 PB/yr |

---

## NFR Checklist

Address all 8 in the Requirements phase — even if only to say "out of scope for this design."

| # | NFR | Key Questions | Typical Target |
|---|-----|--------------|----------------|
| 1 | **Availability** | How many 9s? RTO / RPO? | 99.9% = 8.7 hr/yr downtime |
| 2 | **Latency** | P50 / P99 read? Write ok to be higher? | P99 reads < 100 ms |
| 3 | **Throughput** | Peak QPS? Bursty or steady-state? | Design for 3× average |
| 4 | **Durability** | Can we lose writes? Async replication ok? | Usually 0 data loss |
| 5 | **Consistency** | Strong or eventual? Read-your-writes? | State explicitly per store |
| 6 | **Scalability** | 10× growth in 2 years? Global vs regional? | Always plan for 10× |
| 7 | **Security** | AuthN/AuthZ? PII? Regulatory compliance? | TLS + AuthZ + audit log |
| 8 | **Cost** | Storage cost-sensitive? Managed services? | Call out major trade-offs |

---

## Tech Selection Guide

| Use Case | Go-to Choice | Why / When to Switch |
|----------|-------------|----------------------|
| Relational data + ACID | **PostgreSQL** | Default DB. Switch to CockroachDB if multi-region ACID needed |
| Key-value cache | **Redis** | Sub-ms, rich data structures. Cluster if > 1 TB |
| High write throughput / time-series | **Cassandra** | LSM tree, no joins. Switch to ClickHouse for analytics |
| Document store | **MongoDB** | Flexible schema. Prefer Postgres if schema is known |
| Full-text / semantic search | **Elasticsearch** | Inverted index, BM25. Add vector store for AI search |
| Event streaming (throughput) | **Kafka** | Durable, replayable. Use SQS/RabbitMQ for simple queues |
| Async task queues | **SQS / RabbitMQ** | Push model, DLQ, priority. Use Kafka if replay needed |
| Object / blob storage | **S3 / Azure Blob** | Always. Self-hosted → MinIO |
| Metrics / time-series | **Prometheus + InfluxDB** | Prometheus for scrape; InfluxDB/VictoriaMetrics for long retention |
| Geo-spatial queries | **Redis GEOADD** | GEORADIUS for radius search. PostGIS for polygon queries |
| Distributed lock | **Redis SETNX + TTL** | Fast, simple. Use etcd/ZooKeeper for stronger consistency |
| Relationship / graph data | **Neo4j** | Graph traversal, recommendations. Costly at scale |
| Real-time communication | **WebSocket** | Bidirectional. SSE if server-push only; long-poll as fallback |

---

## Top 10 Rejection Reasons

| # | Reason | Fix |
|---|--------|-----|
| 1 | Skipped requirements — jumped straight to architecture | Open with 5 clarifying questions, every time |
| 2 | No napkin math — zero numbers on the board | Calculate Write QPS + Storage before drawing boxes |
| 3 | One-size-fits-all DB ("I'll use MySQL for everything") | Apply the tech selection table above |
| 4 | Ignored failure modes — no retries, no SPOF discussion | Ask: "What happens if X crashes?" for every component |
| 5 | No trade-off articulation — listed tech without *why* | Template: "I chose X over Y because [reason]; downside is [Z]" |
| 6 | Didn't drive the conversation — waited to be prompted | Lead each phase transition; summarise before moving on |
| 7 | Hand-wavy consistency — said "eventual" with no detail | Name the conflict resolution strategy (LWW, CRDT, saga) |
| 8 | Skipped API design — went from requirements to boxes | Write 3–5 endpoints with method, path, and key fields |
| 9 | Forgot NFRs — designed for functional requirements only | Run the NFR checklist out loud in the Requirements phase |
| 10 | No scaling plan — designed for today, not 10× growth | Always end with: shard key, cache layer, replication factor |

---

## 60-Day Plan

```
PHASE 1 — Foundations         Weeks 1–2   ██████████░░░░ 70% learn / 30% practice
  Days 01–14 · CAP · scaling · caching · DB internals · consistent hashing

PHASE 2 — Building Blocks     Weeks 3–4   ██████████░░░░ 70% learn / 30% practice
  Days 15–28 · Kafka · rate limiting · CQRS · auth · observability

PHASE 3 — Design Heavy        Weeks 5–6   ██████░░░░░░░░ 40% learn / 60% practice
  Days 29–42 · 14 full system designs · YouTube · Uber · WhatsApp · Google Search

PHASE 4 — Interview Sim       Weeks 7–8   ███░░░░░░░░░░░ 20% learn / 80% practice
  Days 43–56 · timed mocks · debriefs · behavioral · speed runs

CAPSTONE                      Days 57–60
  Cheatsheet marathon · RANCS speed runs · final assessment
```

| Phase | Weeks | Learn / Practice | Primary Output |
|-------|-------|-----------------|----------------|
| 01 Foundations | 1–2 | 70 / 30 | 14 theory files + 4 .NET builds |
| 02 Building Blocks | 3–4 | 70 / 30 | 14 theory files + 4 .NET builds |
| 03 Design Heavy | 5–6 | 40 / 60 | 14 system designs + 4 .NET builds |
| 04 Interview Sim | 7–8 | 20 / 80 | 14 mock sessions + debrief logs |
| 05 Capstone | 8 | — | Speed runs + final self-assessment |

---

## Build Projects

13 runnable .NET 8 console projects — each demonstrates one system design concept end-to-end.

| # | Project | Concept | Phase | Run |
|---|---------|---------|-------|-----|
| 1 | `ConsistentHashing` | Partitioning / virtual nodes | 01 | `dotnet run` |
| 2 | `BloomFilter` | Probabilistic membership | 01 | `dotnet run` |
| 3 | `LRUCache` | Eviction policies | 01 | `dotnet run` |
| 4 | `RateLimiter` | Token bucket + sliding window | 01 | `dotnet run` |
| 5 | `CircuitBreaker` | Fault tolerance state machine | 02 | `dotnet run` |
| 6 | `SagaOrchestrator` | Distributed transactions | 02 | `dotnet run` |
| 7 | `EventBus` | Pub-sub, in-memory fanout | 02 | `dotnet run` |
| 8 | `DistributedCache` | Cache-aside, TTL, hit/miss stats | 02 | `dotnet run` |
| 9 | `UrlShortener` | Base62 encoding, redirect | 03 | `dotnet run` |
| 10 | `WebSocketChatServer` | Real-time communication, rooms, DM | 03 | `dotnet run` |
| 11 | `DelayedJobQueue` | Async scheduling, retry, DLQ | 03 | `dotnet run` |
| 12 | `SearchIndexer` | Inverted index, TF-IDF ranking | 03 | `dotnet run` |
| 13 | `MiniNotificationService` | Multi-channel delivery, priority routing | 04 | `dotnet run` |

---

## Design Problems

14 interview-grade problems, each with full RANCS walkthrough, trade-offs table, and interview checklist.

| # | Problem | Difficulty | Key Patterns | Day |
|---|---------|------------|-------------|-----|
| 1 | URL Shortener | 🟡 Medium | Base62, redirect, analytics counter | 29 |
| 2 | Rate Limiter | 🟡 Medium | Token bucket, sliding window, Redis | 30 |
| 3 | Key-Value Store | 🟡 Medium | LSM tree, WAL, compaction | 31 |
| 4 | Distributed Message Queue | 🔴 Hard | Partitioning, consumer groups, DLQ | 32 |
| 5 | News Feed | 🔴 Hard | Fanout-on-write vs read, ranking | 33 |
| 6 | Live Streaming | 🔴 Hard | RTMP ingest, HLS, CDN, ABR | 34 |
| 7 | Web Crawler | 🔴 Hard | BFS frontier, Bloom filter, politeness | 35 |
| 8 | Video Streaming (YouTube) | 🔴 Hard | Transcoding DAG, CDN, adaptive bitrate | 37 |
| 9 | Twitter Feed | 🔴 Hard | Celebrity problem, Redis sorted sets | 38 |
| 10 | Ride Sharing (Uber) | 🔴 Hard | Geohash, 250K loc updates/sec | 39 |
| 11 | Chat App (WhatsApp) | 🔴 Hard | E2E encryption sketch, offline queue | 40 |
| 12 | File Storage (Dropbox) | 🔴 Hard | Chunking, SHA-256 dedup, delta sync | 51 |
| 13 | Ticket Booking | 🔴 Hard | Redis NX lock, virtual waiting room | 49 |
| 14 | Metrics Platform | 🔴 Hard | TSDB, cardinality, downsampling | 54 |

---

## Behavioral Prep

Six STAR stories covering the dimensions FAANG interviewers score at Staff/Principal level.

| # | Theme | Dimension | Story Hook |
|---|-------|-----------|-----------|
| 1 | Scaled a system under pressure | Ownership + execution | Service at breaking point → you diagnosed + fixed it |
| 2 | Technical decision others disagreed with | Judgment + influence | Proposed unpopular tech, backed with data, proved right |
| 3 | Debugged a major production incident | Grace under pressure | Oncall, system down, N users affected, root-caused fast |
| 4 | Improved a process or codebase significantly | Leadership at scale | Identified toil or tech debt, drove measurable improvement |
| 5 | Collaborated across teams on complex project | Cross-functional impact | Competing priorities, you built the bridge, shipped it |
| 6 | Failure you owned and what you learned | Humility + growth | Made wrong call, owned it, changed behaviour permanently |

> Full templates with 60-second scripts and rehearsal log: [`05-capstone/day-59-behavioral-rehearsal.md`](05-capstone/day-59-behavioral-rehearsal.md)

---

## Repo Structure

```
system-design-mastery-60d/
│
├── 00-reference/                   # Quick-lookup cards (keep open during study)
│   ├── napkin-math.md
│   ├── nfr-checklist.md
│   ├── rancs-framework.md
│   ├── rejection-reasons.md
│   └── tech-selection.md
│
├── 01-foundations/                 # Days 01–14
│   ├── theory/                     # day-01.md … day-14.md
│   └── builds/                     # ConsistentHashing · BloomFilter · LRUCache · RateLimiter
│       └── Foundations.sln
│
├── 02-building-blocks/             # Days 15–28
│   ├── theory/                     # day-15.md … day-28.md
│   └── builds/                     # CircuitBreaker · SagaOrchestrator · EventBus · DistributedCache
│       └── BuildingBlocks.sln
│
├── 03-design-heavy/                # Days 29–42
│   ├── theory/                     # day-29.md … day-42.md (14 full system designs)
│   └── builds/                     # UrlShortener · WebSocketChatServer · DelayedJobQueue · SearchIndexer
│       └── DesignHeavy.sln
│
├── 04-interview-simulation/        # Days 43–56
│   ├── theory/                     # day-43.md … day-56.md (mocks, debriefs, drills)
│   ├── mock-debriefs/              # mock-1.md … mock-5.md
│   └── builds/                     # MockInterviewTimer · EstimationCalculator · MiniNotificationService
│       └── InterviewSimulation.sln
│
├── 05-capstone/                    # Days 57–60
│   ├── day-57-cheatsheet-marathon.md
│   ├── day-58-rancs-speed-run.md
│   ├── day-59-behavioral-rehearsal.md
│   └── day-60-final-assessment.md
│
├── cheatsheets/                    # One-page quick-refs
│   ├── caching.md
│   ├── databases.md
│   ├── distributed-systems.md
│   ├── networking.md
│   ├── message-queues.md
│   ├── api-design.md
│   ├── microservices.md
│   ├── security.md
│   └── observability.md
│
├── .github/
│   ├── workflows/dotnet-build.yml  # CI: build all 4 solutions on push
│   └── ISSUE_TEMPLATE/
│       ├── design-problem.md
│       └── build-project.md
│
├── CONTRIBUTING.md
├── LICENSE
└── README.md
```

---

## Quick Start

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8)
- Git
- Any editor — VS Code + C# Dev Kit recommended

### Clone and explore

```bash
git clone https://github.com/<your-username>/system-design-mastery-60d.git
cd system-design-mastery-60d
```

### Run a build project

```bash
# Phase 1 — Consistent Hashing ring demo
cd 01-foundations/builds/ConsistentHashing
dotnet run

# Phase 2 — Circuit Breaker state machine
cd 02-building-blocks/builds/CircuitBreaker
dotnet run

# Phase 3 — WebSocket Chat Server
cd 03-design-heavy/builds/WebSocketChatServer
dotnet run

# Phase 4 — Multi-channel Notification Service
cd 04-interview-simulation/builds/MiniNotificationService
dotnet run
```

### Build an entire solution

```bash
cd 01-foundations/builds     && dotnet build Foundations.sln
cd 02-building-blocks/builds && dotnet build BuildingBlocks.sln
cd 03-design-heavy/builds    && dotnet build DesignHeavy.sln
cd 04-interview-simulation/builds && dotnet build InterviewSimulation.sln
```

### Daily workflow

```
Morning  (30–45 min)  → Read theory file for the day
Afternoon (45–60 min) → Run and extend the matching build project
Evening   (15 min)    → One estimation drill or RANCS speed-run (Day 58 template)
Weekly                → Full timed mock interview (Day 58) + written debrief
```

### Self-scoring rubric

| Score | Signal |
|-------|--------|
| 64–80 / 80 | Strong hire — Staff / Principal |
| 48–63 / 80 | Hire — Senior Engineer |
| 32–47 / 80 | No hire — significant gaps |
| < 32 / 80 | Return to foundations |

---

*"System design interviews reward structured thinking, not perfect knowledge."*

---

**Built by [Shri Krishna Ulithaya](https://github.com) · MIT License © 2026**
