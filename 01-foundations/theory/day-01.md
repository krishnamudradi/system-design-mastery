# Day 1 — Client-Server Architecture, Latency & SLAs

## Key Concepts

### Client-Server Model
The foundational architecture of networked applications. A **client** initiates requests; a **server** processes and responds.

**Request-Response Cycle:**
```
Client → DNS Lookup → IP Resolution
Client → TCP Handshake (3-way: SYN, SYN-ACK, ACK)
Client → HTTP Request → Server
Server → Process → HTTP Response → Client
Client → Render / Process
```

**Key components:**
- **DNS**: Translates domain names to IPs (recursive resolver → root → TLD → authoritative)
- **TCP**: Reliable, ordered, connection-oriented (3-way handshake)
- **HTTP/1.1**: Text protocol, keep-alive connections, head-of-line blocking
- **HTTP/2**: Binary, multiplexed streams, header compression (HPACK), server push
- **HTTP/3**: UDP-based (QUIC), 0-RTT connection, no head-of-line blocking

### Latency
Time for a request to travel from client to server and back.

**Sources of latency:**
1. **Propagation**: Speed of light over distance (~150ms coast-to-coast)
2. **Transmission**: Serializing bits onto the wire
3. **Processing**: Server compute time
4. **Queuing**: Time waiting in buffers

**Latency budgets:**
- Human perception of "instant": < 100ms
- Acceptable web response: < 200ms
- Perceptibly slow: > 1 second
- Unusable: > 10 seconds

### SLAs, SLOs, SLIs

| Term | Full Name | Meaning | Example |
|------|-----------|---------|---------|
| **SLA** | Service Level Agreement | Legal contract with penalties | "99.9% uptime or credit" |
| **SLO** | Service Level Objective | Internal target | "P99 latency < 200ms" |
| **SLI** | Service Level Indicator | Measured metric | "Measured 99.2% uptime this month" |

**Error budgets:** `Error budget = 1 - SLO`. At 99.9% SLO: 8.76 hours/year downtime allowed.

## Trade-offs

| Choice | Pros | Cons |
|--------|------|------|
| HTTP/1.1 | Universal support | Head-of-line blocking |
| HTTP/2 | Multiplexing, compression | TLS required, server complexity |
| HTTP/3 (QUIC) | 0-RTT, no HOL blocking | Less mature, UDP blocked by firewalls |
| Tight SLA (99.99%) | User confidence | Zero downtime tolerance, very expensive |
| Loose SLA (99.9%) | Operational flexibility | 8.7 hr/year downtime acceptable |

## Real-World Examples

- **Google Search**: SLO of < 200ms P99. Uses anycast routing and edge PoPs to minimize propagation latency.
- **Netflix**: P99 API latency < 500ms. Uses adaptive bitrate streaming to hide buffering latency.
- **AWS S3**: 99.999999999% (11 nines) durability SLA — different from availability.

## FAANG Interview Tips

- When asked about latency, immediately reference: L1=1ns, RAM=100ns, SSD=16μs, cross-DC=500μs, internet=150ms
- Distinguish between **latency** (single request) and **throughput** (requests per second) — they're not the same
- Mention that HTTP/2 multiplexing eliminates head-of-line blocking at the HTTP level but not at TCP level → HTTP/3 solves this
- Error budgets show maturity: "We have 43 minutes/month error budget at 99.9% SLO"

## Practice Questions

1. What happens step-by-step when you type `https://google.com` in a browser?
2. How would you reduce P99 latency for a global API from 800ms to under 200ms?
3. A client complains about slow responses. How do you diagnose whether it's latency or throughput?
4. What's the difference between SLA and SLO? Why does it matter?
5. How does HTTP/2 multiplexing reduce latency compared to HTTP/1.1?
