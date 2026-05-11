# Day 10 — Reverse Proxies & API Gateways

## Key Concepts

### Reverse Proxy
A server that sits between clients and backend servers. Clients talk to the proxy; the proxy forwards to backends.

**Functions:**
- **Load balancing**: Distribute requests
- **TLS termination**: Handle HTTPS, forward HTTP internally
- **Caching**: Cache static assets or API responses
- **Compression**: Gzip/Brotli responses
- **Rate limiting**: Basic request throttling
- **Security**: WAF, DDoS protection, IP blocking

**Common reverse proxies:** NGINX, HAProxy, Envoy, Caddy, Traefik

### Forward Proxy vs Reverse Proxy

| Aspect | Forward Proxy | Reverse Proxy |
|--------|--------------|---------------|
| **Serves** | Client side | Server side |
| **Client knows** | Proxy exists | Backend servers don't exist |
| **Use case** | VPN, content filtering | LB, TLS, caching |
| **Examples** | Corporate proxy, Squid | NGINX, Envoy |

### API Gateway
Specialized reverse proxy for microservices. Provides cross-cutting concerns for all services.

**API Gateway responsibilities:**
1. **Authentication/Authorization**: Validate JWT, call auth service
2. **Rate limiting**: Per-user or per-IP request throttling
3. **Request routing**: Route `/api/users/*` to UserService
4. **Request/Response transformation**: Add headers, strip fields
5. **SSL termination**: Handle HTTPS
6. **Logging & observability**: Access logs, distributed tracing injection
7. **Caching**: Cache read-only responses
8. **Circuit breaker**: Stop routing to unhealthy downstream

**Common API Gateways:**
- **Kong**: Open source, plugin ecosystem, declarative config
- **AWS API Gateway**: Managed, integrates with Lambda
- **NGINX Plus**: Enterprise NGINX with API gateway features
- **Envoy**: Cloud-native, used in Istio service mesh
- **Traefik**: Kubernetes-native, automatic routing from K8s services

### Backend for Frontend (BFF) Pattern
Separate API gateway per client type (web, mobile, third-party).

```
Web Client   → BFF Web    → Microservices
iOS Client   → BFF Mobile → Microservices
Partner API  → BFF Public → Microservices
```

**Why BFF:** Mobile needs smaller payloads, different auth, different rate limits.

## Trade-offs

| Decision | Pros | Cons |
|----------|------|------|
| Single API gateway | Simple, centralized | SPOF, bottleneck |
| Multiple BFFs | Client-optimized APIs | More to maintain |
| API gateway auth | Centralized security | Latency per request |
| Service mesh + gateway | Powerful, flexible | Complex to operate |

## Real-World Examples

- **Netflix**: Zuul (in-house gateway) → Envoy. Each device type gets specialized API via BFF
- **Spotify**: API gateway for external developers, BFF per client type
- **Amazon**: API Gateway + Lambda for serverless microservices

## FAANG Interview Tips

- Mention API gateway as the solution for cross-cutting concerns (don't implement auth in each service)
- BFF pattern is the answer to "how do you handle mobile clients with limited bandwidth?"
- Service mesh (Istio/Linkerd) is API gateway for east-west (service-to-service) traffic; API gateway is for north-south (client-to-service)
- Mention rate limiting at the gateway to protect downstream services

## Practice Questions

1. What's the difference between an API gateway and a reverse proxy?
2. How would you implement JWT validation efficiently across 50 microservices?
3. Design an API gateway for a system with web, iOS, and Android clients with different data needs.
4. When would you use a service mesh instead of (or in addition to) an API gateway?
5. Your API gateway is processing 100K req/s. What are the bottlenecks and how do you scale it?
