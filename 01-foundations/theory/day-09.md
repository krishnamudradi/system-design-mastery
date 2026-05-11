# Day 9 — Load Balancing: L4 vs L7

## Key Concepts

### What is Load Balancing?
Distributes incoming requests across multiple backend servers to:
1. Prevent any single server from being overloaded
2. Enable horizontal scaling
3. Provide high availability (route around unhealthy servers)

### L4 vs L7 Load Balancing

| Aspect | L4 (Transport Layer) | L7 (Application Layer) |
|--------|---------------------|----------------------|
| **Works at** | TCP/UDP level | HTTP/HTTPS level |
| **Sees** | IP + port only | Full HTTP request (headers, URL, cookies) |
| **Speed** | Very fast (minimal processing) | Slower (must parse HTTP) |
| **Routing** | IP/port → backend | URL, headers, cookies → backend |
| **TLS** | Pass-through (TLS ends at server) | Termination at LB |
| **Examples** | AWS NLB, HAProxy L4 | AWS ALB, NGINX, Envoy |

### Load Balancing Algorithms

| Algorithm | How | Best For |
|-----------|-----|----------|
| **Round Robin** | Cycle through servers in order | Homogeneous servers, equal request cost |
| **Weighted Round Robin** | Cycle but give more traffic to heavier-weight servers | Mixed server capacities |
| **Least Connections** | Route to server with fewest active connections | Variable request duration |
| **IP Hash** | `hash(client_IP) % N` — same client → same server | Session affinity needs |
| **Random** | Pick a random server | Simple, nearly as good as round-robin |
| **Resource-based** | Route based on CPU/memory metrics | Heterogeneous workloads |

### Health Checks
Load balancers continuously probe backends:
- **Active**: LB sends HTTP GET to `/health` every N seconds
- **Passive**: LB monitors error rates from real traffic

**Circuit breaker** integration: LB removes backend from pool after threshold failures.

### SSL/TLS Termination
```
Client <-- HTTPS --> LB (terminates TLS) --> HTTP --> Backend servers
Benefits: Offload TLS processing from app servers, easier cert management
Risk: Internal traffic unencrypted (mitigate with mTLS)
```

### Sticky Sessions (Session Affinity)
Route same user to same server. Needed for stateful apps.

**Problems:** Defeats purpose of load balancing if one server gets popular user.
**Better approach:** Make services stateless (session in Redis).

## Trade-offs

| Decision | Pros | Cons |
|----------|------|------|
| L4 LB | Fast, less resource | No content-based routing |
| L7 LB | Smart routing, auth, WAF | Higher latency, more resource |
| Sticky sessions | Works for stateful apps | Uneven load, SPOF on server |
| TLS termination at LB | Simple cert management | Unencrypted internal traffic |
| Active health checks | Proactive failure detection | Overhead on healthy servers |

## Real-World Examples

- **AWS ALB**: L7, routes by URL path, host header, query params
- **AWS NLB**: L4, ultra-low latency (< 100μs), preserves client IP, scales to millions of req/s
- **NGINX**: Versatile L7 LB; also used as reverse proxy, API gateway
- **HAProxy**: High-performance L4/L7, used by GitHub, Reddit, Twitter

## FAANG Interview Tips

- Always mention health checks — a load balancer without health checks isn't really fault-tolerant
- L7 LB enables **A/B testing**, **canary deployments** (route 5% to new version by header/cookie)
- For WebSocket: needs sticky sessions or a LB that supports WebSocket upgrade
- Global Load Balancing: combine with DNS (GeoDNS) for cross-region routing

## Practice Questions

1. Explain the difference between L4 and L7 load balancing. When would you use each?
2. How do you handle WebSocket connections behind a load balancer?
3. Your load balancer is a SPOF. How do you make it highly available?
4. Explain how you'd implement a canary deployment using an L7 load balancer.
5. A backend server is responding slowly but not returning errors. How does the load balancer handle this?
