# Day 4 — REST, gRPC & GraphQL

## Key Concepts

### REST (Representational State Transfer)
Architectural style over HTTP. 6 constraints: Stateless, Client-Server, Cacheable, Layered, Uniform Interface, Code-on-Demand.

**REST principles:**
```
GET    /users/{id}         → Read resource
POST   /users              → Create
PUT    /users/{id}         → Full update
PATCH  /users/{id}         → Partial update
DELETE /users/{id}         → Delete
```

**HTTP status codes:**

| Range | Meaning |
|-------|---------|
| 2xx | Success (200 OK, 201 Created, 204 No Content) |
| 3xx | Redirect (301 Permanent, 302 Temporary, 304 Not Modified) |
| 4xx | Client error (400 Bad Request, 401 Unauth, 403 Forbidden, 404 Not Found, 429 Rate Limited) |
| 5xx | Server error (500 Internal, 502 Bad Gateway, 503 Unavailable, 504 Timeout) |

### gRPC
Protocol Buffers over HTTP/2. Contract-first (define `.proto` file, generate code).

**Advantages over REST:**
- Strongly typed — no runtime schema mismatches
- Binary serialization — ~5-10x smaller than JSON
- HTTP/2 multiplexing — multiple streams per connection
- Streaming: unary, server-stream, client-stream, bidirectional

**Disadvantages:**
- Not human-readable (need tooling)
- Browser support requires grpc-web proxy
- Proto schema evolution requires care

### GraphQL
Query language for APIs. Client specifies exactly what data it needs.

```graphql
query {
  user(id: "123") {
    name
    email
    posts(last: 5) {
      title
      createdAt
    }
  }
}
```

**Advantages:** No over-fetching, no under-fetching, single endpoint, self-documenting schema

**Disadvantages:** N+1 query problem (use DataLoader), caching harder (all POSTs), complexity for simple APIs, rate limiting harder

## Trade-offs

| Aspect | REST | gRPC | GraphQL |
|--------|------|------|---------|
| **Transport** | HTTP/1.1+ | HTTP/2 | HTTP/1.1+ |
| **Format** | JSON/XML | Protocol Buffers | JSON |
| **Typing** | Loose | Strict | Strict (schema) |
| **Browser** | Native | Needs proxy | Native |
| **Caching** | HTTP cache (GET) | Manual | Hard (all POST) |
| **Streaming** | SSE/WS | Native (4 modes) | Subscriptions |
| **Best for** | Public APIs | Internal microservices | Mobile/BFF |

## Real-World Examples

- **Twitter/X**: Uses REST for public API, gRPC internally
- **Netflix**: Uses gRPC for inter-service communication (Hystrix wraps it)
- **GitHub**: Offers both REST v3 and GraphQL v4 APIs
- **Shopify**: Heavy GraphQL user (storefront API is GraphQL-first)

## FAANG Interview Tips

- Default to REST for external/public APIs, gRPC for internal service-to-service
- GraphQL shines for mobile apps (avoid over-fetching on slow networks)
- For rate limiting REST: use `X-RateLimit-Limit`, `X-RateLimit-Remaining`, `Retry-After` headers
- API versioning strategies: URI versioning (`/v1/`), header versioning (`Accept: application/vnd.api.v1+json`), query param (`?version=1`)

## Practice Questions

1. When would you choose gRPC over REST for a microservices architecture?
2. How do you handle the N+1 problem in GraphQL?
3. Design an API versioning strategy for a public REST API that must not break existing clients.
4. What are idempotent HTTP methods and why does it matter for retry logic?
5. Compare REST vs GraphQL for a mobile news feed app. Which do you recommend and why?
