# Networking Cheatsheet

## OSI Model Quick Reference

| Layer | # | Name | Protocol Examples | Key Job |
|-------|---|------|-------------------|---------|
| Application | 7 | Application | HTTP, DNS, SMTP, FTP | User-facing data exchange |
| Presentation | 6 | Presentation | TLS/SSL, JPEG, JSON | Encoding, encryption, compression |
| Session | 5 | Session | RPC, NetBIOS | Session setup/teardown/management |
| Transport | 4 | Transport | TCP, UDP | End-to-end delivery, ports, flow control |
| Network | 3 | Network | IP, ICMP, BGP | Routing, logical addressing |
| Data Link | 2 | Data Link | Ethernet, MAC, ARP | Frame delivery on same network |
| Physical | 1 | Physical | Coax, Fiber, Wi-Fi | Raw bits over medium |

**Memory aid:** "All People Seem To Need Data Processing" (top-down, 7→1)

## TCP vs UDP

| Feature | TCP | UDP |
|---------|-----|-----|
| **Connection** | Connection-oriented (3-way handshake) | Connectionless |
| **Reliability** | Guaranteed delivery, retransmission on loss | Best-effort, no retransmit |
| **Ordering** | In-order delivery guaranteed | No ordering guarantee |
| **Flow control** | Yes (sliding window) | No |
| **Congestion control** | Yes (slow start, AIMD) | No |
| **Overhead** | 20-byte header minimum | 8-byte header |
| **Latency** | Higher (handshake + acks) | Lower |
| **Use cases** | HTTP, SMTP, SSH, file transfer | DNS, video streaming, gaming, VoIP |

### TCP 3-Way Handshake
```
Client → SYN               (seq=x)
Server → SYN-ACK           (seq=y, ack=x+1)
Client → ACK               (ack=y+1)
         ↓ Connection established
```

### TCP 4-Way Teardown
```
Client → FIN
Server → ACK
Server → FIN
Client → ACK → TIME_WAIT (2×MSL before closing)
```

## HTTP/1.1 vs HTTP/2 vs HTTP/3

| Feature | HTTP/1.1 | HTTP/2 | HTTP/3 |
|---------|----------|--------|--------|
| **Transport** | TCP | TCP | QUIC (UDP) |
| **Multiplexing** | No (HOL blocking) | Yes (streams over 1 TCP conn) | Yes (independent QUIC streams) |
| **Header compression** | None | HPACK | QPACK |
| **Server push** | No | Yes | Yes (deprecated in practice) |
| **Connection setup** | 1-RTT (TLS adds 2-RTT) | 1-RTT + TLS | 0-RTT or 1-RTT |
| **HOL blocking** | TCP + application level | TCP level only | Eliminated |
| **Binary framing** | No (text) | Yes | Yes |
| **Adoption** | Universal | ~65% | ~30% and growing |
| **Use when** | Legacy support needed | Most modern APIs | Mobile, lossy networks |

## DNS Resolution Steps

```
Browser checks local cache (TTL not expired?)
    ↓ miss
OS checks /etc/hosts (or Windows hosts file)
    ↓ miss
OS queries Recursive Resolver (ISP or 8.8.8.8)
    ↓
Recursive Resolver checks its own cache
    ↓ miss
Recursive Resolver queries Root Nameserver (13 clusters worldwide)
    ↓ returns TLD nameserver address
Recursive Resolver queries TLD Nameserver (.com, .org, etc.)
    ↓ returns Authoritative Nameserver address
Recursive Resolver queries Authoritative Nameserver (Route 53, Cloudflare)
    ↓ returns A/AAAA record (IP address)
Recursive Resolver caches result per TTL, returns to client
    ↓
Client connects to IP address
```

**Record types:** A (IPv4), AAAA (IPv6), CNAME (alias), MX (mail), TXT (verification), NS (nameserver), PTR (reverse lookup)

## CDN Request Flow

```
User → DNS lookup → CDN's Anycast IP (nearest PoP selected by BGP)
    ↓
CDN Edge Node checks cache
    ├─ HIT  → return cached response (adds X-Cache: HIT header)
    └─ MISS → Origin Pull: CDN fetches from origin server
               → caches response by Cache-Control/TTL
               → returns to user
```

**Cache key:** typically `scheme + host + path + (optional query params)`

**Purge strategies:** TTL expiry, tag-based purge (surrogate keys), URL-specific purge, full cache wipe

## Load Balancer Types

| Type | Layer | Routing Criteria | Examples | Use When |
|------|-------|-----------------|---------|----------|
| **L4 (Transport)** | TCP/UDP | IP + port, no packet inspection | AWS NLB, HAProxy (TCP mode) | Ultra-low latency, non-HTTP protocols |
| **L7 (Application)** | HTTP | URL path, headers, cookies, body | AWS ALB, Nginx, Traefik | HTTP routing, A/B testing, SSL termination |
| **DNS-based** | DNS | Geographic, latency, weighted | Route 53, Cloudflare | Multi-region routing |
| **Anycast** | IP | BGP routing, nearest PoP | CDN edge nodes | Global latency reduction |

### L7 Routing Algorithms

| Algorithm | How | Best For |
|-----------|-----|----------|
| **Round Robin** | Rotate through servers | Homogeneous servers |
| **Weighted RR** | More traffic to higher-weight servers | Mixed capacity servers |
| **Least Connections** | Route to server with fewest active conns | Long-lived connections |
| **IP Hash** | Hash(client IP) → server | Session affinity (sticky sessions) |
| **Random + 2 choices** | Pick 2 random, route to least loaded | Large pools |

## Long Polling vs SSE vs WebSocket

| Feature | Long Polling | SSE (Server-Sent Events) | WebSocket |
|---------|-------------|--------------------------|-----------|
| **Direction** | Client → Server (repeated) | Server → Client only | Full duplex (both ways) |
| **Protocol** | HTTP | HTTP (chunked transfer) | ws:// / wss:// (upgraded HTTP) |
| **Connection** | New HTTP request each time | Single persistent HTTP | Single persistent TCP |
| **Latency** | Medium (reconnect overhead) | Low | Lowest |
| **Browser support** | Universal | All modern (not IE) | All modern |
| **Proxy/firewall** | Works everywhere | Works everywhere | May be blocked |
| **Auto-reconnect** | Manual | Built-in (EventSource) | Manual |
| **Overhead** | High (full HTTP headers each req) | Low after connect | Lowest (2-byte framing) |
| **Use when** | Legacy systems, simple notifications | Live feeds, dashboards | Chat, gaming, collaborative editing |

## TLS Handshake Steps (TLS 1.3)

```
Client → ClientHello    (TLS version, cipher suites, key_share)
Server → ServerHello    (chosen cipher, key_share)
         + Certificate  (server's X.509 cert)
         + Finished     (encrypted with derived key)
Client verifies certificate (chain of trust → CA)
Client → Finished       (confirms keys match)
         ↓ 1-RTT complete — encrypted data exchange begins
```

**TLS 1.2 requires 2-RTT. TLS 1.3 reduces to 1-RTT (or 0-RTT resumption).**

**Certificate chain:** Leaf cert → Intermediate CA → Root CA (pinned in OS/browser)

## Common Ports Cheatsheet

| Port | Protocol | Service |
|------|----------|---------|
| 20/21 | TCP | FTP (data/control) |
| 22 | TCP | SSH |
| 25 | TCP | SMTP |
| 53 | TCP/UDP | DNS |
| 80 | TCP | HTTP |
| 110 | TCP | POP3 |
| 143 | TCP | IMAP |
| 443 | TCP | HTTPS (TLS) |
| 465/587 | TCP | SMTP (TLS) |
| 3306 | TCP | MySQL |
| 5432 | TCP | PostgreSQL |
| 6379 | TCP | Redis |
| 9092 | TCP | Kafka |
| 27017 | TCP | MongoDB |
| 2181 | TCP | ZooKeeper |
| 8080 | TCP | HTTP alt / app servers |
| 8443 | TCP | HTTPS alt |
