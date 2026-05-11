# Day 42 — Designing Google Search (Web Search Engine)

> **TLDR**
> Web search is the most complex system in this curriculum. It has three distinct sub-systems:
> **Crawl** (discover and download pages — see Day 35), **Index** (build an inverted index for
> fast term lookup), and **Rank** (score and sort results by relevance and authority). The
> query path must return results in < 200 ms for billions of queries/day against an index of
> 100 billion documents. Key components: inverted index with posting lists, TF-IDF + PageRank,
> index sharding, popular-query caching, query processing pipeline, and Knowledge Graph for
> entity answers.

---

## Key Concepts

### Three Pillars of Web Search

```
  ┌─────────────┐    ┌─────────────┐    ┌─────────────┐
  │   CRAWL     │───►│    INDEX    │───►│    RANK     │
  │             │    │             │    │             │
  │ Web Crawler │    │ Inverted    │    │ TF-IDF +    │
  │ (Day 35)    │    │ Index       │    │ PageRank +  │
  │             │    │ Construction│    │ ML ranking  │
  └─────────────┘    └─────────────┘    └──────┬──────┘
                                               │
                                        ┌──────▼──────┐
                                        │  SERVE      │
                                        │             │
                                        │ Query proc  │
                                        │ pipeline    │
                                        │ < 200 ms    │
                                        └─────────────┘
```

### Inverted Index Construction

An inverted index maps each term to the list of documents containing it.

```
Document corpus:
  doc1: "the quick brown fox"
  doc2: "the lazy dog"
  doc3: "the quick red fox"

Inverted index:
  "the"   → [ (doc1, pos:[0]), (doc2, pos:[0]), (doc3, pos:[0]) ]
  "quick" → [ (doc1, pos:[1]), (doc3, pos:[1]) ]
  "brown" → [ (doc1, pos:[2]) ]
  "fox"   → [ (doc1, pos:[3]), (doc3, pos:[3]) ]
  "lazy"  → [ (doc2, pos:[1]) ]
  "dog"   → [ (doc2, pos:[2]) ]
  "red"   → [ (doc3, pos:[2]) ]

Posting list entry per document:
  { doc_id, term_frequency, positions[], doc_length, PageRank }
```

**Construction pipeline:**
```
Raw HTML (from crawler)
  │
  ▼
Document Parser
  - Tokenise text
  - Remove stop words ("the", "a", "is")
  - Stem / lemmatise ("running" → "run")
  │
  ▼
Forward Index (doc_id → [term, frequency, positions])
  │
  ▼
Inversion step (MapReduce / Spark)
  Map:  (doc_id, term, freq) → key: term, value: (doc_id, freq, positions)
  Sort: by term (shuffle)
  Reduce: per term → sorted posting list by doc_id
  │
  ▼
Inverted Index files (stored on HDFS / GCS)
```

### TF-IDF — Term Relevance Score

```
TF (Term Frequency) — how often does term t appear in document d?
  tf(t, d) = count(t in d) / total_terms(d)   (normalised)

IDF (Inverse Document Frequency) — how rare is term t across all documents?
  idf(t) = log( N / df(t) )
  where N = total docs, df(t) = docs containing t

TF-IDF(t, d) = tf(t, d) × idf(t)

High TF-IDF: term appears frequently in this doc but rarely across all docs → highly relevant
Low TF-IDF:  term is common everywhere ("the") → low signal
```

### PageRank — Link Authority Score

```
PageRank models the probability that a random web surfer lands on page P.

PR(P) = (1 - d) + d × Σ  PR(Q) / OutLinks(Q)
                      Q → P links to P

d = damping factor (typically 0.85)
Iterate until convergence (10-50 iterations on full web graph)

Intuition:
  - A page linked by many high-PR pages gets high PR
  - PR flows through links, dampened by d at each hop
  - Outbound links dilute PR (shared among all outbound links)

Modern ranking uses hundreds of signals beyond PR:
  BERT-based semantic similarity, user engagement signals (CTR, dwell time),
  anchor text, freshness, mobile-friendliness, Core Web Vitals
```

### Index Sharding

```
Two sharding strategies:

By Document ID (doc sharding / horizontal):
  Shard 0: doc_ids 0–100M
  Shard 1: doc_ids 100M–200M
  Query: broadcast to all shards → merge top-K results (scatter-gather)
  Pros: simple to add shards; full ranking per shard
  Cons: every query hits every shard

By Term (term sharding / vertical):
  Shard 0: terms A–M
  Shard 1: terms N–Z
  Query: route each term to correct shard → combine posting lists
  Pros: terms are independent; lower query fan-out for single-term queries
  Cons: multi-term queries require cross-shard joins; poor load balance

Google uses doc sharding:
  100B docs → ~1M shards of 100K docs each
  Each shard fits in memory of one server (~10 GB)
  Each shard ranks independently → final ranker merges top-N from all shards
```

### Query Processing Pipeline

```
User query: "best pizza near me"

Step 1: Query understanding (< 10 ms)
  - Spell correction (Noisy Channel Model / neural spell check)
  - Query expansion ("pizza" → also match "pizzeria", "pizza restaurant")
  - Named entity recognition ("near me" → resolve to user's geolocation)
  - Classified as: local intent query

Step 2: Index lookup (< 50 ms)
  - Tokenise: ["best", "pizza", "near", "me"] (stop words removed: "best", "near")
  - Look up posting lists for "pizza" (+ location filter)
  - Merge posting lists (AND for phrase query, OR for broad match)

Step 3: Scoring (< 100 ms)
  - Compute TF-IDF × PageRank × 200+ other signals for top-N candidates
  - Apply ML ranker (LambdaMART / BERT re-ranker) on top 100 candidates
  - Consider query-specific signals: local proximity, recency, personalisation

Step 4: Result assembly (< 40 ms)
  - Fetch snippets (stored forward index)
  - Fetch Knowledge Graph entity if applicable ("pizza" near a restaurant → map pack)
  - Apply SafeSearch / content policy filters
  - Assemble SERP (Search Engine Results Page)
```

### Caching Popular Queries

```
80/20 rule: 20% of queries account for 80% of traffic (Zipf distribution).

Multi-level cache:
  L1: In-process query result cache (LRU, ~100K entries, < 1 ms)
  L2: Distributed Redis cache (top 10M queries, ~100 GB, < 5 ms)
  L3: Full index lookup (miss — full pipeline, 50–200 ms)

Cache key: normalised(query) + user_country + SafeSearch_setting
  Do NOT include personalisation in cache key (too many variants)
  Personalisation applied in Step 3 on top of cached candidate set

Cache invalidation:
  Breaking news → invalidate query cache for affected topics (event-driven)
  Default TTL: 5 minutes (news) to 24 hours (stable queries like "Python tutorial")
```

### Freshness vs Quality Trade-off

```
Freshness: new content should rank for news/trending queries
Quality: old, highly-linked content ranks well for evergreen queries

Google's solution — Freshness algorithm (QDF: Query Deserves Freshness):
  Detect if query has spike in search volume (trending) →
    boost freshness signal for results
  Static queries ("how to tie a tie"):
    standard TF-IDF + PageRank (quality wins)
  Breaking news ("ukraine war"):
    heavily boosted freshness (minutes old content preferred)

Infrastructure:
  Freshness index: separate index for pages crawled < 48h ago
  Full index: main index for all pages
  Query router: for fresh queries → merge freshness index + main index
```

### Knowledge Graph Sketch

```
Knowledge Graph: structured store of entities and relationships.
  Entity: "Albert Einstein"
  Attributes: { born: 1879, died: 1955, field: "theoretical physics", ... }
  Relations: { won: "Nobel Prize in Physics (1921)", colleague: "Niels Bohr", ... }

Storage:
  Graph DB (Freebase → now Wikidata as data source)
  Indexed for fast entity lookup by name / alias

Query integration:
  Query: "how old is einstein"
  NER detects entity "Einstein" → Knowledge Graph lookup
  Returns structured answer: "Albert Einstein (1879–1955), age at death: 76"
  Displayed as "answer box" above organic results

Scale: Google KG has ~800 billion facts (triples)
```

### Typeahead / Autocomplete — Trie + Redis

```
As user types "goog..." → show completions: "google", "google maps", "google translate"

Data structure:
  Trie (prefix tree) where each node stores:
    - completion candidates (top-K by query frequency)
    - node children for each next character

  In practice: Redis ZRANGEBYLEX for lexicographic range queries on sorted sets
    ZADD completions 0 "google"
    ZADD completions 0 "google maps"
    ZRANGEBYLEX completions "[goog" "[goog\xff"  → all completions starting with "goog"

For personalised completions:
  Blend global completions (query frequency) with personal query history
  Re-rank by personalisation model

Latency requirement: < 50 ms for each keystroke
Scale: Google Suggest handles > 5 billion requests/day
```

---

## .NET 8 Code Snippet — Inverted Index Lookup (In-Memory Demo)

```csharp
public class InvertedIndex
{
    // term → sorted list of (docId, termFrequency)
    private readonly Dictionary<string, List<PostingEntry>> _index = new();

    public void AddDocument(int docId, string text)
    {
        var tokens = Tokenise(text);
        var freq = tokens.GroupBy(t => t).ToDictionary(g => g.Key, g => g.Count());

        foreach (var (term, count) in freq)
        {
            if (!_index.TryGetValue(term, out var list))
                _index[term] = list = [];
            list.Add(new PostingEntry(docId, count));
        }
    }

    // Returns doc IDs matching ALL query terms (AND semantics)
    public IEnumerable<int> Query(string queryText)
    {
        var terms = Tokenise(queryText);
        if (terms.Count == 0) return [];

        // Start with smallest posting list (optimisation)
        var lists = terms
            .Where(_index.ContainsKey)
            .OrderBy(t => _index[t].Count)
            .Select(t => _index[t].Select(p => p.DocId).ToHashSet())
            .ToList();

        if (lists.Count == 0) return [];

        // Intersect all posting lists
        return lists.Aggregate((a, b) => a.Intersect(b).ToHashSet());
    }

    private static List<string> Tokenise(string text)
    {
        var stopWords = new HashSet<string> { "the", "a", "an", "is", "in", "of" };
        return text.ToLowerInvariant()
            .Split([' ', ',', '.', '!', '?'], StringSplitOptions.RemoveEmptyEntries)
            .Where(t => !stopWords.Contains(t))
            .ToList();
    }
}

public record PostingEntry(int DocId, int TermFrequency);
```

---

## .NET 8 Code Snippet — Typeahead with Redis Sorted Set

```csharp
public class TypeaheadService(IDatabase redis)
{
    private const string CompletionsKey = "search:completions";

    // Called when user submits a query — increment its score
    public async Task RecordQueryAsync(string query)
    {
        string normalised = query.Trim().ToLowerInvariant();
        await redis.SortedSetIncrementAsync(CompletionsKey, normalised, 1);
    }

    // Called on each keystroke — returns top-K completions for prefix
    public async Task<IEnumerable<string>> GetCompletionsAsync(
        string prefix, int topK = 10)
    {
        string normPrefix = prefix.Trim().ToLowerInvariant();

        // ZRANGEBYLEX requires all scores to be 0 (lexicographic ordering)
        // In production: use a dedicated sorted set per prefix bucket,
        // or Elasticsearch prefix query for scale
        var entries = await redis.SortedSetRangeByValueAsync(
            CompletionsKey,
            min: normPrefix,
            max: normPrefix + "\xff",
            take: topK);

        return entries.Select(e => e.ToString());
    }
}
```

---

## Key Trade-offs

| Decision | Option A | Option B | Recommendation |
|---|---|---|---|
| Index sharding | By term | By document | By document (doc sharding); simpler scaling, full per-shard ranking |
| Query results cache | No cache | Multi-level (L1 + Redis) | Cache popular queries; 20% of queries = 80% of traffic |
| Freshness | Single index | Dual index (fresh + main) | Dual index; enables freshness boost without polluting quality signals |
| Ranking | TF-IDF only | TF-IDF + PageRank + ML | Full ML pipeline; TF-IDF alone far too naive at scale |
| Typeahead | Trie in memory | Redis sorted set | Redis for distributed deployment; Trie for single-node prototypes |
| Knowledge Graph | Third-party API | Own graph | Own graph at Google's scale; third-party for most systems |
| Spell correction | Dictionary lookup | Neural language model | Neural (BERT-based) for context-aware correction |

---

## Interview Checklist

- [ ] State the three pillars: Crawl (Day 35), Index (inverted index), Rank (TF-IDF + PageRank + ML)
- [ ] Explain inverted index construction: tokenise → forward index → inversion MapReduce step
- [ ] Define TF-IDF: TF = term frequency in doc; IDF = log(N/df); multiply for relevance score
- [ ] Explain PageRank: iterative link authority propagation; damping factor 0.85
- [ ] Describe doc sharding (scatter-gather): each query hits all shards, merge top-K
- [ ] Explain query processing pipeline: spell correct → NER → term lookup → scoring → assembly
- [ ] Describe multi-level query cache with Redis and invalidation on breaking news
- [ ] Explain freshness vs quality: QDF (Query Deserves Freshness) for trending queries
- [ ] Describe dual index: freshness index (< 48h) merged with main index on fresh queries
- [ ] Sketch Knowledge Graph: entity-attribute-relation triples, answer boxes
- [ ] Describe typeahead: Redis ZRANGEBYLEX for prefix queries; < 50 ms per keystroke
- [ ] Estimate scale: 8.5 billion searches/day; 100B+ indexed documents; < 200 ms query time

---

## Cross-References

- **Day 31** — MapReduce / Spark for inverted index construction (batch processing)
- **Day 32** — Doc sharding = horizontal sharding; consistent hashing for index node routing
- **Day 34** — Cache-aside for query results; rate limiting for scraper abuse prevention
- **Day 35** — Web Crawler is the "Crawl" pillar of this system — read together
- **Day 38** — Trending topics (Count-Min Sketch) = similar to QDF freshness detection
- **Day 41** — Hashtag search (Elasticsearch) is a mini inverted index — same underlying concepts
