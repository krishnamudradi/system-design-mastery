# Day 17 — API Design & Versioning

## Key Concepts

### REST API Design Principles

**Resource naming:**
```
Good:  GET /users/{id}/orders
Bad:   GET /getUserOrders?userId=123

Good:  POST /orders
Bad:   POST /createOrder
```

**Pagination patterns:**
| Pattern | How | Pros | Cons |
|---------|-----|------|------|
| **Offset** | `?page=2&limit=20` | Simple, random access | Inconsistent on insert/delete |
| **Cursor** | `?after=eyJpZCI6MTIzfQ==` | Stable, scalable | No random access |
| **Keyset** | `?after_id=123&limit=20` | Efficient DB query | Requires sort key |

Use **cursor-based** for large datasets (Twitter timeline, feeds).

**Idempotency keys:**
```
POST /payments
Idempotency-Key: client-generated-uuid
```
Server stores key → same request twice = same response, single charge.

### API Versioning Strategies

| Strategy | Example | Pros | Cons |
|----------|---------|------|------|
| **URI versioning** | `/v1/users`, `/v2/users` | Explicit, easy to test | URL changes, not RESTful |
| **Header versioning** | `Accept: application/vnd.api.v2+json` | Clean URLs | Less visible, hard to test in browser |
| **Query param** | `?version=2` | Simple | Pollutes query params |
| **Semantic versioning** | Date-based `2024-01-01` | Stripe's approach | Need date maintenance |

**Stripe's approach:** `Stripe-Version: 2024-06-20` — version is a date. Each version is backward-compatible snapshot.

### Breaking vs Non-Breaking Changes

**Non-breaking (safe to add):**
- New optional request fields
- New response fields
- New endpoints
- New enum values (if consumers ignore unknown)

**Breaking (require new version):**
- Removing fields
- Changing field types
- Changing required → optional
- Changing semantics of existing field

### Rate Limiting Response Headers
```
HTTP/1.1 429 Too Many Requests
X-RateLimit-Limit: 1000
X-RateLimit-Remaining: 0
X-RateLimit-Reset: 1704067200
Retry-After: 3600
```

### Error Response Design
```json
{
  "error": {
    "code": "RESOURCE_NOT_FOUND",
    "message": "User with ID 123 not found",
    "requestId": "req_abc123",
    "details": [
      { "field": "userId", "issue": "not_found" }
    ]
  }
}
```

## Trade-offs

| Decision | Pros | Cons |
|----------|------|------|
| URI versioning | Simple, explicit | URL proliferation |
| Header versioning | Clean URLs | Harder to test/debug |
| Cursor pagination | Stable for feeds | No random access |
| Offset pagination | Random access | Unstable on data changes |

## Real-World Examples

- **Stripe**: Date-based versioning, webhook versioning, idempotency keys
- **GitHub**: URI versioning (`/v3`), moving to GraphQL v4
- **Twitter API v2**: Cursor-based pagination for timelines

## FAANG Interview Tips

- Idempotency is critical for payment APIs and any state-changing operation
- Cursor pagination is the right answer for any feed or timeline (social, activity)
- OpenAPI/Swagger spec first — document before you implement
- Backward compatibility: old clients must work on new server

## Practice Questions

1. Design the API for a URL shortener. Include create, redirect, and analytics endpoints.
2. How do you implement idempotency in a payment API?
3. Which pagination strategy would you use for a social media feed? Why?
4. A client is using v1 of your API and you need to deploy a breaking change. What's your process?
5. Design error response format for an API used by third-party developers.
