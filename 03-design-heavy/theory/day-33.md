# Day 33 — Multi-Tenancy & SaaS Architecture

## Key Concepts

### Multi-Tenancy Models

| Model | Description | Isolation | Cost | Examples |
|-------|-------------|---------|------|---------|
| **Silo** | Separate infrastructure per tenant | High | High | Enterprise: Snowflake VPC |
| **Bridge** | Shared infra, separate DB per tenant | Medium | Medium | GitHub orgs |
| **Pool** | Shared infra, shared DB (tenant_id column) | Low | Low | Slack (at scale) |

### Pool Model (Shared DB)
```sql
-- Every table has tenant_id
CREATE TABLE orders (
  id UUID PRIMARY KEY,
  tenant_id UUID NOT NULL REFERENCES tenants(id),
  -- ...
  INDEX idx_tenant (tenant_id)
);

-- Row-level security (PostgreSQL)
ALTER TABLE orders ENABLE ROW LEVEL SECURITY;
CREATE POLICY tenant_isolation ON orders
  USING (tenant_id = current_setting('app.current_tenant')::UUID);
```

**Risks:**
- **Noisy neighbor**: High-traffic tenant degrades others
- **Security**: Bug in tenant isolation = data leak
- **Compliance**: GDPR right-to-erasure harder (data mixed)

**Mitigations:**
- Rate limit per tenant
- Resource quotas per tenant
- Tenant-level circuit breakers
- PostgreSQL Row-Level Security

### Bridge Model (Separate DB per Tenant)
```
Tenant A → Database A (shard-a.db.example.com)
Tenant B → Database B (shard-b.db.example.com)
Routing: tenant_id → DB connection string (from config/service registry)
```

**Pros:** Strong isolation, per-tenant scaling, easy deletion (GDPR)
**Cons:** N × database overhead, connection management, schema migrations × N

### Tenant Onboarding
```
POST /api/tenants → Create tenant record → Provision resources:
  - Database schema/connection (bridge) or tenant_id (pool)
  - Default admin user
  - Feature flags / plan
  - Rate limit buckets
→ Return tenant subdomain (acme.saas.com)
```

### Tenant Routing
```
Subdomain routing:
  acme.saas.com → API Gateway → extract "acme" → lookup tenant → route

JWT-based:
  JWT contains { tenantId: "uuid-abc" }
  Middleware extracts tenantId → sets DB context

Custom domain:
  api.acme.com → CNAME → saas.com → SNI header → tenant lookup
```

## Trade-offs

| Model | Isolation | Cost/Tenant | Compliance | Best For |
|-------|-----------|-------------|------------|---------|
| Silo | Excellent | Very high | Easy | Enterprise, regulated |
| Bridge | Good | Medium | Good | Mid-market SaaS |
| Pool | Fair | Very low | Complex | SMB, high-volume SaaS |

## Real-World Examples

- **Salesforce**: Pool model (shared Oracle DBs, tenant_id everywhere)
- **GitHub**: Bridge model (separate DBs per org cluster)
- **Snowflake**: Silo model (VPC per enterprise customer)
- **Slack**: Pool model (sharded by workspace)

## FAANG Interview Tips

- Lead with the question: "What are the tenant isolation requirements and compliance needs?"
- PostgreSQL RLS is the clean answer for pool model security
- Noisy neighbor is the most common pool-model problem — always mention rate limiting per tenant
- Schema migrations in bridge model: use flyway/liquibase with per-tenant scripts or shared schema registry

## Practice Questions

1. Compare silo, bridge, and pool multi-tenancy models. When would you use each?
2. How do you implement tenant isolation in a shared database using PostgreSQL?
3. A noisy tenant is consuming 80% of your shared cluster's resources. How do you handle it?
4. Design the tenant onboarding flow for a SaaS product that must provision in < 5 seconds.
5. How do you handle GDPR "right to erasure" requests in a pool-model multi-tenant system?
