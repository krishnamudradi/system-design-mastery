# Day 54 — Metrics & Monitoring System (Datadog / Prometheus)

## Key Concepts
- Pull model (Prometheus scrapes) vs push model (StatsD/Datadog agent pushes)
- Time-series data: (metric_name, tags, timestamp, value)
- Downsampling: raw 10s → 1min → 1hr → 1day for long retention at low cost
- Alerting pipeline: threshold → anomaly detection → PagerDuty/Slack
- Cardinality explosion: too many unique tag combinations → OOM in TSDB

## Architecture Notes
```
Services → Agent (push) / Prometheus (pull)
                    ↓
             Ingestion API (Kafka buffer)
                    ↓
          Time-Series DB (InfluxDB / Victoria Metrics)
                    ↓
          [Query Engine] [Downsampler] [Alerting Engine]
                    ↓              ↓              ↓
               Grafana        Cold Storage    PagerDuty
```
- Write path: agent batches metrics every 10s, sends to Kafka, consumers write to TSDB
- Query path: Grafana issues PromQL/InfluxQL, query engine fans out to shards, merges results
- Alerting: evaluate rules every 30s against recent data, deduplicate, route to oncall

## Trade-offs

| Approach A — Pull model (Prometheus) | Approach B — Push model (StatsD/Datadog) |
|---|---|
| Simple: no agent needed | Works behind firewalls/NAT |
| Scrape failures detectable | Lower latency to ingest |
| Harder for ephemeral services | Easier for lambda/short-lived jobs |
| Prefer for long-running services | Prefer for serverless/ephemeral |

## RANCS Walkthrough
- **R** — Ingest metrics from 10K services, store 1 year, query p99 latency, alert on anomalies
- **A** — Agent → Kafka → TSDB (sharded) → Query Engine → Grafana + Alerter → PagerDuty
- **N** — 10K services × 100 metrics × 1 write/10s = 100K writes/sec; 1 year @ 10B data points
- **C** — Kafka, InfluxDB/VictoriaMetrics, Downsampler, Alert Engine, Grafana, PagerDuty
- **S** — Shard TSDB by metric hash; replicate 3×; downsample to control storage growth

## Mistakes to Avoid
- High-cardinality tags (e.g. user_id as tag) → cardinality explosion
- No downsampling → storage explodes after 30 days
- Alerting directly on raw data → noisy, flapping alerts
- No Kafka buffer → TSDB overwhelmed during traffic spikes
- Forgetting the query latency SLO (dashboards must load in <3s)

## Reflection
> Cardinality is the #1 gotcha in monitoring system design. If you proactively mention "I'd avoid using user_id as a tag due to cardinality explosion," you signal production experience immediately.
