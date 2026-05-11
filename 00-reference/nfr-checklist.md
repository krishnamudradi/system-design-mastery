# NFR Checklist for System Design Interviews

> In the Requirements phase, explicitly state and get agreement on NFRs. Don't assume.

## The 8 Core NFRs

### 1. Availability
**Questions to ask:**
- How many nines of availability are required?
- What is the acceptable RTO (Recovery Time Objective)?
- What is the acceptable RPO (Recovery Point Objective)?
- Active-active or active-passive failover?

**Typical values:**
| SLA | Downtime/year | Downtime/month |
|-----|---------------|----------------|
| 99% | 87.6 hours | 7.2 hours |
| 99.9% | 8.76 hours | 43.8 minutes |
| 99.99% | 52.6 minutes | 4.38 minutes |
| 99.999% | 5.26 minutes | 26 seconds |

**Design implications:** Multi-AZ deployment, health checks, circuit breakers, graceful degradation

---

### 2. Latency
**Questions to ask:**
- What is the P50/P99 read latency target?
- Is write latency OK to be higher than read latency?
- Synchronous or async acceptable for writes?

**Typical targets:**
| Operation | Target |
|-----------|--------|
| Cache read | < 1 ms |
| DB read (indexed) | < 10 ms |
| API response | < 100 ms P99 |
| Batch job | minutes–hours |

**Design implications:** Cache layers, DB indexes, async writes, CDN for static assets

---

### 3. Throughput
**Questions to ask:**
- What is the expected QPS at steady state?
- What is peak QPS (assume 3× steady)?
- Is the workload read-heavy or write-heavy?
- Bursty or steady traffic pattern?

**Design implications:** Horizontal scaling, read replicas, write sharding, load balancing

---

### 4. Durability
**Questions to ask:**
- Can we lose any writes? Is data loss acceptable?
- Is async replication acceptable, or must writes be synchronous?
- How long is data retained?

**Design implications:** WAL, synchronous replication, backup strategy, data retention policy

---

### 5. Consistency
**Questions to ask:**
- Do users need to read their own writes immediately?
- Is stale data acceptable for reads? How stale?
- Are cross-entity transactions required?

**Consistency models:**
| Model | Description | Use Case |
|-------|-------------|----------|
| Linearizability | Total order, like single machine | Financial transactions |
| Sequential | Each client sees consistent order | Collaborative editing |
| Causal | Causally related ops ordered | Social feeds |
| Read-your-writes | You see your own writes | User profile updates |
| Eventual | Eventually consistent | DNS, shopping carts |

---

### 6. Scalability
**Questions to ask:**
- What is the expected growth rate (DAU, data volume)?
- Global or regional? Single-region or multi-region?
- Vertical or horizontal scaling preference?

**Design implications:** Stateless services, database sharding, consistent hashing, auto-scaling

---

### 7. Security
**Questions to ask:**
- Is authentication/authorization required?
- Is PII or sensitive data involved? Any compliance (HIPAA, GDPR, PCI)?
- Are there audit logging requirements?

**Design implications:** TLS everywhere, OAuth/OIDC, RBAC, data encryption at rest, audit logs

---

### 8. Cost
**Questions to ask:**
- Is storage cost a primary concern?
- Prefer managed services (higher cost, less ops) or self-managed?
- Is compute cost sensitive (serverless vs. always-on)?

**Design implications:** Cold storage for old data, spot instances, efficient compression

---

## Quick Decision Matrix

| System Type | Priority NFRs |
|-------------|---------------|
| Social media feed | Availability, Latency, Scalability |
| Payment system | Durability, Consistency, Security |
| Search engine | Throughput, Latency, Scalability |
| Real-time chat | Latency, Throughput, Availability |
| File storage | Durability, Availability, Cost |
| Analytics platform | Throughput, Cost, Eventual Consistency |
| Ride-sharing | Latency, Consistency, Availability |

## Interview Tip

After listing NFRs, summarize: *"Based on these NFRs, this is an AP system (from CAP) with focus on low-latency reads. I'll optimize for availability and accept eventual consistency for the feed."*
