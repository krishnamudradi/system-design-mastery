# Day 26 — Encryption, TLS & OWASP Top 10

## Key Concepts

### Encryption Types

| Type | How | Key | Use Case |
|------|-----|-----|---------|
| **Symmetric** | Same key encrypt/decrypt | AES-256 | Data at rest, bulk data |
| **Asymmetric** | Public encrypt, private decrypt | RSA-2048, ECDSA | TLS handshake, signatures |
| **Hashing** | One-way (no decrypt) | SHA-256, bcrypt | Password storage, integrity |

### TLS (Transport Layer Security)
```
TLS 1.3 Handshake (1 RTT):
  Client → ServerHello + KeyShare
  Server → Certificate + Finished
  Client → Finished + Application Data (immediately)
```

**Certificate chain:** Let's Encrypt cert → Intermediate CA → Root CA (in browser trust store)

**mTLS (Mutual TLS):** Both client and server present certificates. Used for service-to-service auth.

### Password Storage
```
NEVER: Store plaintext passwords
NEVER: Store MD5/SHA1 hashes (rainbow tables)
DO: bcrypt/Argon2id/scrypt with per-user salt

bcrypt(password + salt, cost=12):
  - cost=12 → 2^12 iterations → ~100ms per hash
  - Slow by design (brute-force resistant)
```

### OWASP Top 10 (2021)

| # | Risk | Prevention |
|---|------|-----------|
| A01 | Broken Access Control | RBAC, deny-by-default, test auth |
| A02 | Cryptographic Failures | TLS everywhere, bcrypt, AES-256 |
| A03 | Injection (SQL, Command, LDAP) | Parameterized queries, input validation |
| A04 | Insecure Design | Threat modeling, security requirements |
| A05 | Security Misconfiguration | Hardened defaults, least privilege |
| A06 | Vulnerable Components | Dependency scanning (Snyk, Dependabot) |
| A07 | Auth & Session Failures | MFA, secure tokens, rate limit login |
| A08 | Data Integrity Failures | Code signing, CORS, CSP |
| A09 | Logging & Monitoring Failures | SIEM, anomaly detection |
| A10 | SSRF | Allowlists, block internal ranges |

### SQL Injection
```sql
-- VULNERABLE:
query = "SELECT * FROM users WHERE email = '" + userInput + "'"
-- Input: ' OR '1'='1 → returns all users

-- SAFE (parameterized):
query = "SELECT * FROM users WHERE email = @email"
-- Input sanitized by driver
```

### SSRF (Server-Side Request Forgery)
```
Attacker sends: POST /api/fetch?url=http://169.254.169.254/metadata
Server fetches → AWS EC2 metadata → IAM credentials exposed

Prevention:
- Allowlist allowed URLs/domains
- Block private IP ranges (10.x, 172.16.x, 169.254.x)
- Use DNS pinning
```

## Trade-offs

| Decision | Pros | Cons |
|----------|------|------|
| TLS 1.3 | Faster, more secure | Requires TLS 1.3 support |
| mTLS | Strong service-to-service auth | Certificate management complexity |
| bcrypt high cost | Brute-force resistant | Slower on high-volume auth |
| Encrypt at rest | Data safe if disk stolen | Performance overhead |

## FAANG Interview Tips

- Mention encryption at rest (AES-256) AND in transit (TLS 1.3) for any sensitive data
- SQL injection: "We use parameterized queries exclusively, enforced by code review and SAST tools"
- SSRF is the most relevant vulnerability for microservices — always mention allowlisting outbound requests
- Mention: SIEM for log aggregation, anomaly detection for breach detection

## Practice Questions

1. Explain the TLS 1.3 handshake. How is it faster than TLS 1.2?
2. Why is bcrypt preferred over SHA-256 for password hashing?
3. A user reports SQL injection vulnerability. Walk through your response and fix.
4. What is SSRF? Give an example and explain prevention.
5. Design security controls for a healthcare API handling patient records.
