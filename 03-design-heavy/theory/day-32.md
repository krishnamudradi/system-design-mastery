# Day 32 — AI/ML System Design: RAG & LLM Infrastructure

## Key Concepts

### ML System Components

```
Data Collection → Feature Engineering → Model Training → Model Serving → Monitoring
     ↑_________________________________Feedback Loop_____________________________|
```

**Feature Store:**
- Centralizes feature computation and serving
- Offline features: computed by batch jobs, stored in data warehouse
- Online features: computed in real-time or pre-materialized in Redis
- Examples: Feast, Tecton, AWS SageMaker Feature Store

### Model Serving

| Pattern | Description | Use Case |
|---------|-------------|---------|
| **REST API** | Model wrapped as HTTP service | Low throughput |
| **Batch inference** | Process millions offline | Recommendations, emails |
| **Streaming inference** | Kafka → model → Kafka | Fraud detection |
| **Edge inference** | Model on device | Mobile (iOS Core ML, TFLite) |

**Inference latency targets:**
- Fraud detection: < 100ms (real-time)
- Recommendation: < 500ms (async ok)
- Image generation: seconds (async)
- LLM completion: seconds (streaming)

### RAG (Retrieval-Augmented Generation)

```
User query
    ↓
Embed query → Vector DB search → Retrieve top-K relevant docs
    ↓
Construct prompt: [system] + [retrieved docs] + [user query]
    ↓
LLM (GPT-4, Claude) → Generate answer grounded in retrieved docs
    ↓
Return to user
```

**Vector database:** Stores document embeddings (high-dimensional vectors). ANN (Approximate Nearest Neighbor) search.
- **Examples:** Pinecone, Weaviate, Qdrant, pgvector (PostgreSQL extension)
- **ANN algorithms:** HNSW (Hierarchical Navigable Small World), IVF (Inverted File Index)

**RAG pipeline:**
```
Ingestion:
  Documents → Chunking (512 tokens) → Embedding model → Vector DB

Retrieval:
  Query → Embedding → ANN search → Top-K chunks → LLM context
```

### LLM Infrastructure

**Challenges at scale:**
- **Token cost**: LLM calls are expensive (input + output tokens)
- **Latency**: LLM inference = seconds, not ms
- **Rate limits**: Provider rate limits (TPM/RPM)
- **Context window**: Limited context (32K–200K tokens)

**Optimization strategies:**
| Strategy | Description | Saves |
|----------|-------------|-------|
| **Prompt caching** | Cache prompt prefix responses | 50%+ cost on repeated system prompts |
| **Semantic caching** | Cache by query embedding similarity | 20–80% cost reduction |
| **Smaller models** | Fine-tuned small model for specific tasks | 10–100× cheaper |
| **Streaming** | Stream tokens as generated | Perceived latency |
| **Batching** | Group multiple requests | GPU utilization |

### A/B Testing ML Models
```
Traffic split:
  80% → Model v1 (production)
  20% → Model v2 (challenger)

Metrics: click-through rate, conversion, user satisfaction
Promote v2 if statistically significant improvement
```

## Trade-offs

| Decision | Pros | Cons |
|----------|------|------|
| RAG vs fine-tuning | No retraining, fresh data | More latency, larger prompts |
| Fine-tuning | Domain-specific, fast | Expensive, stale |
| Cloud LLM | No infrastructure | Cost, data privacy, latency |
| Self-hosted LLM | Privacy, cost at scale | Infra complexity |

## FAANG Interview Tips

- RAG is the answer to "how do you build a chatbot with company knowledge base"
- Mention chunking strategy: chunk size (512 tokens) + overlap (50 tokens) affects retrieval quality
- Semantic caching with vector similarity: cache hit if cosine similarity > 0.95
- For latency: LLM streaming + skeleton UI makes 5s feel like 1s

## Practice Questions

1. Design a document Q&A system for a company's internal knowledge base.
2. What is RAG and when would you use it instead of fine-tuning?
3. How do you reduce LLM API costs at scale?
4. Design the infrastructure for a real-time fraud detection system using ML.
5. How do you A/B test two recommendation models in production?
