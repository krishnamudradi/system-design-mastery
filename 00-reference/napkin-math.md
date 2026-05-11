# Napkin Math Quick Reference

> Master these numbers. Recite them without thinking. Interviewers notice.

## Latency Numbers

| Operation | Latency | Human Scale |
|-----------|---------|-------------|
| L1 cache reference | 1 ns | 1 second |
| Branch mispredict | 5 ns | 5 seconds |
| L2 cache reference | 4 ns | 4 seconds |
| Mutex lock/unlock | 25 ns | 25 seconds |
| Main memory (RAM) | 100 ns | 100 seconds |
| Compress 1 KB (Snappy) | 3 μs | 50 minutes |
| Send 1 KB over 1 Gbps | 10 μs | 2.5 hours |
| SSD random read | 16 μs | 4.4 hours |
| Read 1 MB sequentially (RAM) | 250 μs | 2.9 days |
| Same datacenter round trip | 500 μs | 5.8 days |
| Read 1 MB sequentially (SSD) | 1 ms | 11.6 days |
| HDD disk seek | 2–10 ms | 23–116 days |
| Read 1 MB sequentially (HDD) | 20 ms | 7.8 months |
| Cross-continent round trip | 150 ms | ~5 years |

## Scale Numbers

| Metric | Value | Notes |
|--------|-------|-------|
| 1M requests/day | ~12 QPS | Small service |
| 10M requests/day | ~116 QPS | Growing service |
| 100M requests/day | ~1,200 QPS | Mid-tier |
| 1B requests/day | ~12,000 QPS | Large service |
| Redis throughput | ~100K QPS | In-memory |
| Kafka throughput | ~100K msg/s | Disk-backed |
| PostgreSQL (write) | ~10K QPS | With indexes |
| MySQL (read, indexed) | ~50K QPS | Read replicas help |
| Single TCP connection | ~100 Mbps | |
| Gigabit Ethernet | 1 Gbps | ~125 MB/s |

## Storage Sizes

| Unit | Bytes | Example |
|------|-------|---------|
| KB | 10³ | Tweet text |
| MB | 10⁶ | JPEG photo |
| GB | 10⁹ | Movie file |
| TB | 10¹² | Large DB |
| PB | 10¹⁵ | Facebook photos |

## Key Formulas

```
QPS          = DAU × avg_requests_per_user / 86,400
Peak QPS     = QPS × 3       (3× multiplier is standard)
Storage/day  = records × avg_record_size
Total Storage = Storage/day × retention_days
Bandwidth    = QPS × avg_response_size
Cache size   = hot_data_fraction × total_data_size
              (80/20 rule: 20% of data = 80% of traffic)
Replicas     = bandwidth_in / bandwidth_per_replica
```

## Common System Estimates (Practice These)

### Twitter
- DAU: 200M, 5 tweets/day read, 0.1 tweets/day write
- Read QPS: 200M × 5 / 86,400 ≈ **11,600 QPS** (peak ~35K)
- Write QPS: 200M × 0.1 / 86,400 ≈ **232 QPS**
- Storage/tweet: 280 chars + metadata ≈ 1 KB
- Storage/day: 200M × 0.1 × 1KB ≈ **20 GB/day**

### URL Shortener (like bit.ly)
- DAU: 100M, 1 create / 10 reads per day
- Write QPS: 100M × 1 / 86,400 ≈ **1,160 QPS**
- Read QPS: 100M × 10 / 86,400 ≈ **11,600 QPS** (peak ~35K)
- URL record: 500 bytes → Storage: 1,160 × 500B × 86,400 ≈ **50 GB/day**
- After 5 years: ~90 TB

### Chat System (WhatsApp-scale)
- DAU: 2B, 40 messages/day
- Write QPS: 2B × 40 / 86,400 ≈ **926K QPS** (compressed to ~30K active users)
- Message size: 100 bytes → Bandwidth: 926K × 100B ≈ **93 MB/s**
- Storage: 926K × 100B × 86,400 ≈ **8 TB/day**

## Self-Grade Checklist

- [ ] Stated DAU/MAU and conversion rate
- [ ] Calculated QPS (and Peak QPS = ×3)
- [ ] Estimated storage per record
- [ ] Calculated total storage with retention
- [ ] Estimated bandwidth (read + write)
- [ ] Identified cache size (20% rule)
- [ ] Named a design implication from the math
