# Day 5 — SQL vs NoSQL

## Key Concepts

### SQL (Relational Databases)
Structured data in tables with defined schemas. Uses SQL query language. Supports JOINs, ACID transactions, indexes.

**When to use SQL:**
- Data has relationships (foreign keys, joins)
- ACID transactions required (payments, orders)
- Complex queries with aggregations
- Schema is stable and well-defined

### NoSQL Categories

| Category | Examples | Data Model | Best For |
|----------|---------|------------|----------|
| Key-Value | Redis, DynamoDB | key → blob | Cache, sessions, simple lookups |
| Document | MongoDB, Firestore | JSON documents | Flexible schema, nested data |
| Wide-Column | Cassandra, HBase | Column families | High write throughput, time-series |
| Graph | Neo4j, Amazon Neptune | Nodes + edges | Social graphs, recommendations |

### Scaling Comparison

| Aspect | SQL | NoSQL |
|--------|-----|-------|
| **Horizontal scale** | Hard (sharding complex) | Native (designed for it) |
| **Vertical scale** | Common (bigger machine) | Less needed |
| **Schema** | Rigid (migrations required) | Flexible |
| **Transactions** | Multi-row ACID | Usually single-document or none |
| **Query flexibility** | High (any SQL) | Limited (by partition key) |

### PostgreSQL Key Features
- MVCC for concurrent access
- JSONB column type (document-like)
- Partial indexes, expression indexes
- Window functions, CTEs
- Foreign Data Wrappers (query external DBs)
- Logical replication

### Cassandra Key Features
- Partition key determines which node stores data
- Clustering key determines sort order within partition
- Write path: Commit log → MemTable → SSTable
- Read path: Check MemTable → SSTable (Bloom filter first)
- Tombstones for deletes (be careful of tombstone accumulation)
- CQL: like SQL but without JOINs

## Trade-offs

| Decision | Pros | Cons |
|----------|------|------|
| SQL for primary store | ACID, flexible queries, familiar | Horizontal scale complexity |
| Cassandra for writes | Insane write throughput | No JOINs, eventual consistency |
| MongoDB for flexibility | Schema evolution easy | Consistency weaker, no joins |
| Polyglot persistence | Best tool per job | Operational complexity |

## Real-World Examples

- **Instagram**: PostgreSQL for user data, Cassandra for activity feeds (high write volume)
- **Netflix**: Cassandra for viewing history (time-series, global, high write)
- **Airbnb**: MySQL for core data, Elasticsearch for search
- **Uber**: PostgreSQL → Schemaless (built on MySQL) → Docstore

## FAANG Interview Tips

- Key question: *"What are the access patterns?"* — this drives DB choice more than anything
- Cassandra partition key design is critical: bad key = hot spots
- MongoDB's flexible schema is both a feature and a footgun — schema validation recommended in production
- Mention polyglot persistence: different DBs for different services is the norm at scale

## Practice Questions

1. You're building a system for IoT sensor data from 10M devices, each sending one reading per minute. What database do you choose and how do you model the data?
2. Compare Cassandra and MongoDB. When would you choose each?
3. How do you shard a PostgreSQL database? What are the challenges?
4. Design a data model in Cassandra for a chat application where you need to fetch the last 100 messages in a conversation.
5. A startup is choosing between PostgreSQL and MongoDB for a new app. What questions do you ask before recommending one?
