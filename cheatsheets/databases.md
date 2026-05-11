# Database Cheatsheet

## SQL vs NoSQL Decision Tree

```
Need ACID transactions?
├─ Yes → PostgreSQL / MySQL
└─ No → What's your access pattern?
          ├─ Key-value lookups → Redis / DynamoDB
          ├─ Document / flexible schema → MongoDB
          ├─ High write throughput, time-series → Cassandra
          ├─ Full-text search → Elasticsearch
          ├─ Graph traversal → Neo4j
          └─ Time-series metrics → InfluxDB / TimescaleDB
```

## Index Types

| Index Type | Structure | Best For | Avoid When |
|------------|-----------|----------|------------|
| **B-Tree** | Balanced tree | Range queries, equality, ORDER BY | Write-heavy (updates costly) |
| **Hash** | Hash table | Exact equality only | Range queries |
| **Inverted** | Token → doc list | Full-text search | Structured queries |
| **Bitmap** | Bit array | Low-cardinality columns (gender, status) | High-cardinality |
| **GiST** | Generalized tree | Geospatial, range types (PostgreSQL) | Simple equality |
| **Partial** | B-Tree with WHERE | Filtered subset | Full-table scans |
| **Covering** | Includes extra cols | Index-only scans | Write-heavy tables |
| **Composite** | Multi-column | Multi-column WHERE / ORDER | Single-column queries |

### B-Tree Index Rules
1. Leftmost prefix rule: `(a, b, c)` index helps `WHERE a=?`, `WHERE a=? AND b=?`, but NOT `WHERE b=?`
2. Cannot skip columns in composite index
3. Can use for range on last column only

## Normalization vs Denormalization

| Approach | Pros | Cons | Use When |
|----------|------|------|----------|
| **Normalized (3NF)** | No redundancy, easy updates | Expensive JOINs | OLTP, write-heavy |
| **Denormalized** | Fast reads, no JOINs | Update anomalies, storage | OLAP, read-heavy |
| **Materialized Views** | Pre-computed, fast reads | Refresh cost | Reporting, aggregations |

## Replication Strategies

| Strategy | Description | Pros | Cons |
|----------|-------------|------|------|
| **Single-leader** | One primary, multiple replicas | Simple, strong consistency | Primary bottleneck |
| **Multi-leader** | Multiple writable primaries | Geographic distribution | Conflict resolution |
| **Leaderless** | All nodes accept writes (Dynamo-style) | No SPOF | Quorum complexity |

**Quorum:** `W + R > N` for strong consistency. E.g., N=3, W=2, R=2.

## Sharding Strategies

| Strategy | How | Pros | Cons |
|----------|-----|------|------|
| **Range** | Shard by value range | Simple, range queries easy | Hot spots if uneven |
| **Hash** | Shard by hash(key) | Even distribution | Range queries hard |
| **Directory** | Lookup table → shard | Flexible | Lookup table SPOF |
| **Consistent hashing** | Ring with virtual nodes | Minimal redistribution | More complex |

## CAP Theorem Quick Reference

- **CA systems**: Single-node RDBMS (no partition tolerance by design)
- **CP systems**: HBase, Zookeeper, etcd (sacrifice availability)
- **AP systems**: Cassandra, DynamoDB, CouchDB (sacrifice consistency)

In practice: choose **AP + eventual consistency** for most web workloads, **CP** for leader election and locks.

## ACID vs BASE

| ACID | BASE |
|------|------|
| Atomicity | Basically Available |
| Consistency | Soft state |
| Isolation | Eventually consistent |
| Durability | |
| PostgreSQL, MySQL | Cassandra, DynamoDB |
