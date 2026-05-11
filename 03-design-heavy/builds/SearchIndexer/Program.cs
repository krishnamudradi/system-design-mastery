using SearchIndexer;

Console.WriteLine("=== Inverted Index Search Engine Demo ===");
Console.WriteLine();

// --- Index 20 documents ---
var index = new InvertedIndex();

var documents = new (int id, string title, string content)[]
{
    (1,  "Consistent Hashing",         "Consistent hashing distributes keys across nodes using a ring. Virtual nodes improve distribution balance. Used in Cassandra, DynamoDB, and Memcached."),
    (2,  "CAP Theorem",                "CAP theorem states distributed systems can guarantee at most two of: Consistency, Availability, Partition tolerance. Networks always partition."),
    (3,  "Database Indexing",          "B-tree indexes support range queries. Hash indexes are faster for equality. Composite indexes must match query column order. Index selectivity matters."),
    (4,  "Kafka Architecture",         "Kafka uses topics, partitions, and consumer groups. Producers write to partition leaders. Consumers track offsets. Replication provides durability."),
    (5,  "Redis Data Structures",      "Redis supports strings, lists, sets, sorted sets, and hashes. Sorted sets use a skip list and hash table. TTL enables cache expiry."),
    (6,  "Load Balancing Algorithms",  "Round-robin, least-connections, IP-hash, and consistent hashing are common load balancing algorithms. Layer-4 vs layer-7 load balancers differ in OSI layer."),
    (7,  "Rate Limiting",              "Token bucket and sliding window are rate limiting algorithms. Leaky bucket smooths burst traffic. Redis is common for distributed rate limiting counters."),
    (8,  "Distributed Locks",          "Redis SETNX implements distributed locks. Redlock uses majority quorum. ZooKeeper ephemeral nodes provide leader election and distributed locking."),
    (9,  "CQRS Pattern",               "Command Query Responsibility Segregation separates read and write models. Read model can be denormalized for fast queries. Event sourcing pairs well with CQRS."),
    (10, "Event Sourcing",             "Event sourcing stores state changes as immutable events. Current state is derived by replaying events. Provides audit log and temporal queries."),
    (11, "Microservices Patterns",     "Microservices use service mesh, API gateway, circuit breaker, and bulkhead patterns. Service discovery uses Consul or Kubernetes DNS."),
    (12, "Circuit Breaker Pattern",    "Circuit breaker prevents cascading failures. States: closed, open, half-open. Hystrix and Polly implement circuit breaker pattern in Java and .NET."),
    (13, "Database Sharding",          "Sharding partitions data horizontally. Range sharding and hash sharding are strategies. Consistent hashing enables dynamic resharding without full rebalance."),
    (14, "CDN Architecture",           "Content delivery networks cache static assets at edge nodes. Cache invalidation uses TTL or event-driven purge. CloudFront and Fastly are popular CDNs."),
    (15, "Elasticsearch Internals",    "Elasticsearch uses an inverted index with TF-IDF and BM25 scoring. Shards are Lucene indexes. Refresh and flush control index visibility and durability."),
    (16, "Bloom Filters",              "Bloom filters test set membership with no false negatives but possible false positives. Cassandra uses bloom filters to avoid unnecessary SSTable reads."),
    (17, "Write-Ahead Log",            "Write-ahead log records changes before applying them. PostgreSQL WAL enables point-in-time recovery. Kafka log is a distributed write-ahead log."),
    (18, "Two-Phase Commit",           "Two-phase commit coordinates distributed transactions. Phase 1: prepare. Phase 2: commit or abort. Blocking protocol vulnerable to coordinator failure."),
    (19, "Saga Pattern",               "Saga pattern manages distributed transactions without 2PC. Choreography uses events; orchestration uses a central coordinator. Compensating transactions handle rollback."),
    (20, "API Gateway Patterns",       "API gateway handles authentication, rate limiting, routing, and protocol translation. Kong, AWS API Gateway, and NGINX are popular implementations."),
};

Console.WriteLine($"Indexing {documents.Length} system design documents...");
foreach (var (id, title, content) in documents)
    index.Index(id, $"{title} {content}");

Console.WriteLine($"  Unique terms indexed: {index.VocabularySize:N0}");
Console.WriteLine($"  Documents indexed:    {index.DocumentCount}");
Console.WriteLine();

// --- Search queries ---
string[] queries = ["consistent hashing", "distributed locks redis", "rate limiting algorithms", "event sourcing CQRS", "index"];

foreach (var query in queries)
{
    Console.WriteLine($"--- Search: \"{query}\" ---");
    var results = index.Search(query, topK: 5).ToList();
    if (results.Count == 0)
    {
        Console.WriteLine("  (no results)");
    }
    else
    {
        foreach (var (docId, score) in results)
        {
            var doc = documents.First(d => d.id == docId);
            Console.WriteLine($"  [{docId,2}] score={score:F4}  \"{doc.title}\"");
        }
    }
    Console.WriteLine();
}

Console.WriteLine("Design Notes:");
Console.WriteLine("  - Inverted index: term -> list of (docId, frequency) pairs");
Console.WriteLine("  - TF-IDF: rare terms across corpus (high IDF) get higher weight");
Console.WriteLine("  - Production: Elasticsearch uses BM25 (BM25 > TF-IDF for short docs)");
Console.WriteLine("  - Scale: shard the index; each shard holds a subset of documents");
Console.WriteLine("  - Updates: mark-delete old doc + re-index (Lucene segment merges)");
