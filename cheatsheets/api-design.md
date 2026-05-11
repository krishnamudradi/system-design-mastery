# API Design Cheatsheet

## REST HTTP Verbs + Status Codes

| Method | Safe? | Idempotent? | Request Body | Typical Success | Use For |
|--------|-------|-------------|--------------|-----------------|---------|
| GET | Yes | Yes | No | 200 OK | Read resource |
| POST | No | No | Yes | 201 Created | Create resource, trigger action |
| PUT | No | Yes | Yes | 200 OK / 204 No Content | Replace full resource |
| PATCH | No | No* | Yes | 200 OK / 204 No Content | Partial update |
| DELETE | No | Yes | Rarely | 204 No Content | Delete resource |
| HEAD | Yes | Yes | No | 200 OK | Check existence/headers only |
| OPTIONS | Yes | Yes | No | 200 OK | CORS preflight, capability discovery |

*PATCH can be made idempotent with conditional headers (`If-Match`).

### Common Status Codes

| Code | Name | When to Use |
|------|------|-------------|
| 200 | OK | Successful GET, PUT, PATCH |
| 201 | Created | Successful POST that created a resource |
| 202 | Accepted | Request accepted for async processing |
| 204 | No Content | Successful DELETE or PUT with no body |
| 301 | Moved Permanently | Permanent redirect (update bookmarks) |
| 302 | Found | Temporary redirect |
| 304 | Not Modified | Conditional GET; client cache is fresh |
| 400 | Bad Request | Malformed syntax, validation failure |
| 401 | Unauthorized | Missing or invalid authentication |
| 403 | Forbidden | Authenticated but lacks permission |
| 404 | Not Found | Resource does not exist |
| 405 | Method Not Allowed | HTTP verb not supported on endpoint |
| 409 | Conflict | Duplicate resource, optimistic lock conflict |
| 410 | Gone | Resource permanently deleted |
| 422 | Unprocessable Entity | Semantic validation failure (invalid field values) |
| 429 | Too Many Requests | Rate limit exceeded |
| 500 | Internal Server Error | Unexpected server error |
| 502 | Bad Gateway | Upstream returned invalid response |
| 503 | Service Unavailable | Overload or maintenance |
| 504 | Gateway Timeout | Upstream timeout |

## REST vs GraphQL vs gRPC Decision Matrix

| Criteria | REST | GraphQL | gRPC |
|---------|------|---------|------|
| **Best for** | Public APIs, simple CRUD | Complex queries, multiple clients | Internal microservices, streaming |
| **Protocol** | HTTP/1.1 or HTTP/2 | HTTP/1.1 or HTTP/2 | HTTP/2 (required) |
| **Schema** | OpenAPI/Swagger (optional) | Strongly typed SDL (required) | Protocol Buffers (required) |
| **Over/under-fetching** | Over-fetching common | Solved (client specifies fields) | Solved (binary, compact) |
| **Caching** | Easy (HTTP cache, CDN) | Hard (POST-based queries) | Not built-in |
| **Browser support** | Native | Native | Needs grpc-web proxy |
| **Code generation** | Optional | Available | First-class (protoc) |
| **Learning curve** | Low | Medium | Medium-high |
| **Streaming** | Limited (SSE) | Subscriptions | Full bidirectional streaming |
| **Versioning** | URL / header / content-type | Schema evolution (additive) | Field numbers (backward compat) |
| **Error model** | HTTP status codes | Always 200, errors in body | Status codes (google.rpc.Status) |

## Pagination Patterns

| Pattern | How | Pros | Cons | Use When |
|---------|-----|------|------|----------|
| **Offset / Limit** | `?offset=20&limit=10` | Simple, supports random page jumps | Skips/duplicates on concurrent writes; slow for large offsets | Small, stable datasets |
| **Page number** | `?page=3&per_page=10` | Human-friendly URLs | Same issues as offset | Admin UIs, simple lists |
| **Cursor-based** | `?after=eyJpZCI6MTAwfQ==` (opaque) | Stable under inserts/deletes | No random access, cursor must be stored | Social feeds, infinite scroll |
| **Keyset / Seek** | `?after_id=1000&after_ts=...` | Fast on indexed columns, stable | Requires sortable indexed key; no random page jump | Time-ordered data, large tables |
| **Time-based** | `?since=2024-01-01T00:00:00Z` | Natural for events | Duplicates in same-second bucket | Event logs, activity feeds |

### Cursor Pagination Response Shape
```json
{
  "data": [...],
  "pagination": {
    "next_cursor": "eyJpZCI6MTAwfQ==",
    "prev_cursor": "eyJpZCI6ODF9",
    "has_next": true,
    "has_prev": true,
    "total_count": 9472
  }
}
```

## Idempotency Key Pattern

```
Client generates UUID → includes in header: Idempotency-Key: <uuid>
Server receives request:
    1. Check idempotency store (Redis/DB) for this key
    2. Key found AND completed → return cached response (same status + body)
    3. Key found AND in-progress → return 409 Conflict (or wait)
    4. Key not found → process request, store result with key (TTL ~24h)
```

**Use for:** payment processing, order creation, email sends — any non-idempotent POST/PATCH.

**Header:** `Idempotency-Key: 550e8400-e29b-41d4-a716-446655440000`

## API Versioning Strategies

| Strategy | Example | Pros | Cons |
|---------|---------|------|------|
| **URL path** | `/v1/users`, `/v2/users` | Explicit, cacheable, easy to route | URL bloat; version in wrong abstraction layer |
| **Query param** | `?version=2` | Easy to add | Easy to forget; pollutes query string |
| **Custom header** | `X-API-Version: 2` | Clean URLs | Not visible in browser; harder to cache |
| **Content negotiation** | `Accept: application/vnd.api.v2+json` | REST-pure approach | Complex for clients; poor CDN cache hit |
| **Semantic versioning** | `v1.2.3` (semver) | Communicates breaking vs compatible | Over-engineering for most APIs |

**Recommendation:** URL versioning for public APIs (`/v1/`); header versioning for internal APIs.

## Rate Limit Header Conventions

```
Standard (IETF draft):
  RateLimit-Limit: 1000          # requests allowed in window
  RateLimit-Remaining: 750       # requests left in current window
  RateLimit-Reset: 1735689600    # Unix timestamp window resets
  Retry-After: 3600              # seconds to wait (on 429)

GitHub-style:
  X-RateLimit-Limit: 5000
  X-RateLimit-Remaining: 4987
  X-RateLimit-Reset: 1735689600
  X-RateLimit-Used: 13
  X-RateLimit-Resource: core
```

### Rate Limiting Algorithms

| Algorithm | How | Pros | Cons |
|-----------|-----|------|------|
| **Fixed Window** | Counter resets every N seconds | Simple | Burst at window boundary |
| **Sliding Window Log** | Log timestamps; count in last N sec | Accurate | Memory-intensive |
| **Sliding Window Counter** | Weighted blend of current+previous window | Good approximation, low memory | Slightly inaccurate |
| **Token Bucket** | Tokens added at rate R; consume 1/request | Allows bursts | State per client |
| **Leaky Bucket** | Queue requests; process at fixed rate | Smooth output | Drops bursts; adds latency |

## Common API Security Headers

| Header | Value Example | Purpose |
|--------|---------------|---------|
| `Strict-Transport-Security` | `max-age=31536000; includeSubDomains` | Force HTTPS, prevent downgrade |
| `Content-Security-Policy` | `default-src 'self'` | Prevent XSS, restrict resource loading |
| `X-Content-Type-Options` | `nosniff` | Prevent MIME type sniffing |
| `X-Frame-Options` | `DENY` | Prevent clickjacking |
| `Referrer-Policy` | `strict-origin-when-cross-origin` | Control referrer info leakage |
| `Permissions-Policy` | `geolocation=()` | Disable browser APIs |
| `Cache-Control` | `no-store` (sensitive data) | Prevent caching of private data |
| `Authorization` | `Bearer <jwt>` | Carry auth token |
| `X-Request-ID` | `uuid` | Correlate requests across services |

## OpenAPI Spec Skeleton

```yaml
openapi: 3.1.0
info:
  title: My Service API
  version: 1.0.0
  description: Short description of what this API does

servers:
  - url: https://api.example.com/v1

security:
  - bearerAuth: []

paths:
  /users/{userId}:
    get:
      summary: Get user by ID
      operationId: getUserById
      tags: [Users]
      parameters:
        - name: userId
          in: path
          required: true
          schema:
            type: string
            format: uuid
      responses:
        "200":
          description: User found
          content:
            application/json:
              schema:
                $ref: "#/components/schemas/User"
        "404":
          $ref: "#/components/responses/NotFound"
        "429":
          $ref: "#/components/responses/RateLimited"

components:
  schemas:
    User:
      type: object
      required: [id, email]
      properties:
        id:
          type: string
          format: uuid
        email:
          type: string
          format: email
        createdAt:
          type: string
          format: date-time

  responses:
    NotFound:
      description: Resource not found
      content:
        application/json:
          schema:
            $ref: "#/components/schemas/Error"
    RateLimited:
      description: Rate limit exceeded
      headers:
        Retry-After:
          schema:
            type: integer

    Error:
      type: object
      required: [code, message]
      properties:
        code:
          type: string
        message:
          type: string
        details:
          type: array
          items:
            type: object

  securitySchemes:
    bearerAuth:
      type: http
      scheme: bearer
      bearerFormat: JWT
```
