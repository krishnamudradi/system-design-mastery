# Day 22 — Elasticsearch & Search Systems

## Key Concepts

### Inverted Index
Core data structure of search engines.

```
Documents:
  Doc1: "The quick brown fox"
  Doc2: "The lazy dog"
  Doc3: "Quick brown dog"

Inverted Index:
  "the"   → [Doc1, Doc2]
  "quick" → [Doc1, Doc3]
  "brown" → [Doc1, Doc3]
  "fox"   → [Doc1]
  "lazy"  → [Doc2]
  "dog"   → [Doc2, Doc3]

Query "quick brown":
  "quick" → {Doc1, Doc3}
  "brown" → {Doc1, Doc3}
  Intersection → {Doc1, Doc3}, ranked by TF-IDF or BM25
```

### Elasticsearch Architecture

- **Index**: Collection of documents (like a DB table)
- **Shard**: Primary index unit (Lucene index), distributed across nodes
- **Replica**: Copy of a shard for HA + read scaling
- **Node**: Single ES instance
- **Cluster**: Multiple nodes

**Relevance scoring:** BM25 (default in ES 5+)
- TF (Term Frequency): More occurrences in doc = more relevant
- IDF (Inverse Document Frequency): Common across all docs = less relevant
- Field length: Shorter fields with term = more relevant

**Query types:**
| Query | Use Case |
|-------|---------|
| `match` | Full-text search on analyzed text |
| `term` | Exact value (keyword, number) |
| `range` | Date/number ranges |
| `bool` | Combine queries (must/should/must_not) |
| `multi_match` | Search across multiple fields |
| `nested` | Search within nested objects |
| `function_score` | Custom scoring (boost by popularity) |

### Search System Architecture

```
Write path:
  Data source → Kafka → Indexer Service → Elasticsearch (bulk index)

Read path:
  Client → Search API → Elasticsearch → Rank & Filter → Return results
```

**Sync vs async indexing:**
- Sync: immediate consistency, slower writes
- Async (via Kafka): high write throughput, ~seconds lag

## Trade-offs

| Decision | Pros | Cons |
|----------|------|------|
| Elasticsearch for search | Rich features, scalable | Not a primary DB, consistency |
| Dual-write DB + ES | Simpler | Consistency issues |
| CDC → Kafka → ES | Reliable sync | Latency, complexity |
| More shards | Parallelism | Memory overhead, diminishing returns |

## Real-World Examples

- **GitHub**: Elasticsearch for code search (billions of files)
- **Wikipedia**: Elasticsearch for article search
- **Airbnb**: Elasticsearch for listing search with geo-filtering
- **Uber**: Elasticsearch for driver/trip search + analytics

## FAANG Interview Tips

- ES is NOT a primary DB — use it alongside PostgreSQL/MongoDB
- Change Data Capture (CDC) with Debezium → Kafka → ES is the production-grade sync pattern
- Explain inverted index clearly — it's the key differentiator vs B-Tree
- For typeahead: use `search_as_you_type` field type or `prefix` queries with small response

## Practice Questions

1. Explain how an inverted index enables fast full-text search.
2. How do you keep Elasticsearch in sync with your primary database?
3. Design a search system for a job listing platform with filters (location, salary, skills).
4. How does BM25 scoring work? What factors influence relevance?
5. Your Elasticsearch cluster is slow on write-heavy traffic. How do you optimize it?
