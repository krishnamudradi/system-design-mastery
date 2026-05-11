# Day 3 — TCP/IP, HTTP & DNS

## Key Concepts

### OSI Model (7 Layers)
```
7 Application  — HTTP, DNS, SMTP
6 Presentation — TLS/SSL, encoding
5 Session      — Session management
4 Transport    — TCP, UDP
3 Network      — IP, routing
2 Data Link    — Ethernet, MAC
1 Physical     — Cables, radio waves
```

### TCP vs UDP

| Property | TCP | UDP |
|----------|-----|-----|
| Connection | Yes (3-way handshake) | No |
| Reliability | Guaranteed delivery | Best-effort |
| Ordering | Ordered | Unordered |
| Overhead | Higher (ACK, retransmit) | Lower |
| Use case | HTTP, file transfer, email | DNS, video stream, gaming |

### TCP 3-Way Handshake
```
Client → SYN           → Server
Client ← SYN-ACK       ← Server
Client → ACK           → Server
[Connection established — 1.5 RTT]
```
TLS adds 1 additional RTT (TLS 1.2) or 0 (TLS 1.3 with 0-RTT).

### DNS Resolution
```
Browser → OS cache → Local DNS cache → Recursive resolver →
Root nameserver → TLD (.com) nameserver → Authoritative nameserver
→ Returns IP → Cache with TTL
```

**DNS record types:**

| Record | Purpose |
|--------|---------|
| A | Domain → IPv4 |
| AAAA | Domain → IPv6 |
| CNAME | Alias → another domain |
| MX | Mail server |
| TXT | Verification, SPF/DKIM |
| NS | Authoritative nameserver |

**DNS TTL trade-off:** Low TTL = fast failover but high DNS load. High TTL = less load but slow failover.

### HTTP Evolution

| Version | Transport | Key Feature |
|---------|-----------|-------------|
| HTTP/1.0 | TCP | New connection per request |
| HTTP/1.1 | TCP | Keep-alive, pipelining (but HOL blocking) |
| HTTP/2 | TCP | Multiplexing, HPACK compression, server push |
| HTTP/3 | QUIC (UDP) | 0-RTT, connection migration, no TCP HOL blocking |

### HTTPS / TLS
- TLS 1.2: 2 RTT handshake before data
- TLS 1.3: 1 RTT handshake; 0-RTT for resumed sessions
- Certificate validation: CN/SAN check, CA chain, CRL/OCSP

## Trade-offs

| Choice | Pros | Cons |
|--------|------|------|
| HTTP/2 | Multiplexing, header compression | TLS required, complex |
| HTTP/3 | No TCP HOL blocking, 0-RTT | UDP may be firewalled |
| Low DNS TTL | Fast failover | High resolver load |
| High DNS TTL | Cached, fast | Slow to propagate changes |

## Real-World Examples

- **Google**: Uses anycast to route DNS queries to nearest resolver
- **Cloudflare**: HTTP/3 is default, largest HTTP/3 deployment
- **Netflix**: Uses DNS-based routing for regional load balancing

## FAANG Interview Tips

- DNS is your first layer of load balancing (round-robin DNS, GeoDNS)
- Mention connection pooling — reusing TCP connections avoids handshake overhead
- Know that HTTPS is not a separate protocol — it's HTTP over TLS over TCP
- HTTP/2 server push is deprecated in Chrome — use preload hints instead

## Practice Questions

1. Explain the full flow of a HTTPS request from browser to server.
2. How does DNS enable geographic load balancing?
3. What is head-of-line blocking and how does HTTP/2 mitigate it? How does HTTP/3 solve it completely?
4. A user complains that after a DNS change, they still see the old IP. What's happening and how do you fix it?
5. Design a highly available DNS system. What are the failure modes?
