# Day 59 — Capstone Design Challenge 3: Global Identity & Auth Platform (Okta / Auth0 Style)

> **Challenge type:** Full-system design  
> **Difficulty:** Staff/Principal Engineer level  
> **Time allowed:** 60 minutes (self-timed)  
> **Prerequisite modules:** 01 Foundations, 02 Building Blocks, 03 Design Heavy

---

## Problem Statement

Design a global Identity and Access Management (IAM) platform similar to Okta or Auth0. The system must support multi-tenant authentication, SSO via SAML 2.0 and OIDC, MFA, session management at scale, token rotation, account takeover detection, per-tenant rate limiting, audit logging, and GDPR-compliant data deletion. Scale: 1 billion users across 100,000 enterprise tenants, 500K authentication requests per second at peak.

---

## Step 1: Requirements Clarification (RANCS — R)

### Functional Requirements

- **Authentication:** Username/password, social OAuth (Google, GitHub, Microsoft), SAML 2.0, OIDC.
- **Multi-Factor Authentication (MFA):** TOTP (Google Authenticator), SMS OTP, WebAuthn/FIDO2, push notification.
- **Single Sign-On (SSO):** SAML IdP and SP roles. OIDC Authorization Code flow with PKCE.
- **Session Management:** Sliding session windows, absolute session expiry, concurrent session limits.
- **Token Management:** JWT access tokens (short-lived), opaque refresh tokens (long-lived), token rotation, token revocation.
- **Account Takeover (ATO) Detection:** Anomalous login detection (geo-velocity, device fingerprint, failed attempt patterns).
- **Rate Limiting:** Per-tenant, per-user, per-IP limiting to prevent brute force and DoS.
- **Audit Logging:** Immutable log of every auth event for compliance and forensics.
- **GDPR:** Right to erasure — delete all PII for a user across all tiers within 30 days.
- **Admin API:** Tenant provisioning, user management, policy configuration.

### Non-Functional Requirements

| NFR | Target |
|-----|--------|
| Availability | 99.999% (5.26 min/year — auth is critical infrastructure) |
| Latency (authentication) | P99 < 200ms |
| Latency (token validation) | P99 < 5ms (inline in every API call) |
| Throughput (peak) | 500K auth requests/sec |
| Scalability | 1 billion users, 100K tenants |
| Security | Secrets encrypted at rest (AES-256), TLS 1.3 in transit, FIPS 140-2 HSM for signing keys |
| Compliance | SOC 2 Type II, ISO 27001, GDPR, HIPAA-eligible |
| RTO | < 30 seconds (regional failover) |
| RPO | 0 (no auth events lost) |

### Scale Estimates (Napkin Math)

```
Total users: 1 billion
Daily active users (DAU): 100 million (10% of total)

Auth requests/day:  100M * 5 sessions/day = 500M/day
Auth QPS (avg):     500M / 86,400 = ~5,800 QPS
Auth QPS (peak):    5,800 * 86 = ~500,000 QPS
                    (9 AM Monday morning — everyone logs in at once)

Token validation: every API call validates JWT
  1B users * 50 API calls/day = 50B validations/day = ~580K/sec avg
  → solved by stateless JWT (no network call needed for non-revoked tokens)
  → revocation list checked via bloom filter in memory

Session storage:
  100M concurrent sessions * 500 bytes = 50 GB (fits in Redis cluster)

User storage:
  1B users * 2 KB profile = 2 TB user data
  Split: auth data (password hash, MFA secret, tenant_id) vs. profile data

Audit logs:
  500M auth events/day * 1 KB = 500 GB/day raw
  Compressed (10:1): 50 GB/day
  7-year retention: 50 GB * 365 * 7 = ~128 TB
```

---

## Step 2: API Design (RANCS — A)

### Authentication Endpoints (OIDC / OAuth 2.0)

```
GET  /authorize?response_type=code&client_id=X&redirect_uri=Y&scope=openid+email&state=Z&code_challenge=W
     → Redirects to login page or IdP (SAML)

POST /oauth/token
  grant_type=authorization_code&code=A&code_verifier=V&client_id=X&redirect_uri=Y
  → { access_token, token_type, expires_in, refresh_token, id_token }

POST /oauth/token
  grant_type=refresh_token&refresh_token=R&client_id=X
  → { access_token, refresh_token (rotated), expires_in }

POST /oauth/revoke
  token=R&token_type_hint=refresh_token
  → 200 OK

GET  /.well-known/openid-configuration    → OIDC discovery document
GET  /.well-known/jwks.json               → JSON Web Key Set (public keys for JWT verification)
```

### MFA Endpoints

```
POST /mfa/enroll
  { type: "totp" }
  → { qr_code_url, secret }   (user scans QR with authenticator app)

POST /mfa/verify
  { type: "totp", code: "123456", mfa_token: "..." }
  → { access_token, ... } or 401

POST /mfa/challenge/sms
  → Sends OTP to registered phone

POST /mfa/challenge/webauthn/options
  → WebAuthn PublicKeyCredentialRequestOptions

POST /mfa/challenge/webauthn/verify
  { assertion: {...} }
  → 200 OK or 401
```

### User Management (Admin API)

```
POST   /api/v2/users                          → Create user
GET    /api/v2/users/{userId}                 → Get user
PATCH  /api/v2/users/{userId}                 → Update user
DELETE /api/v2/users/{userId}                 → GDPR erasure (soft delete → async purge)
GET    /api/v2/users/{userId}/sessions        → List sessions
DELETE /api/v2/users/{userId}/sessions/{id}   → Revoke session
GET    /api/v2/users/{userId}/logs            → Auth event log for user
```

### SAML Endpoints

```
GET  /saml/metadata                           → SAML SP metadata XML
POST /saml/acs                                → Assertion Consumer Service (receive SAML assertion)
GET  /saml/idp/sso?SAMLRequest=...            → IdP SSO initiation
GET  /saml/idp/slo                            → Single Logout
```

---

## Step 3: Core Architecture

### System Components

```
                    ┌───────────────────────────────────────────────────┐
                    │            Global Anycast Load Balancer            │
                    │       (Cloudflare / AWS Global Accelerator)        │
                    └──────────────┬────────────────────────────────────┘
                                   │
          ┌────────────────────────┴───────────────────────────────┐
          │                                                        │
   ┌──────▼──────┐                                        ┌───────▼──────┐
   │  Auth API   │                                        │  Admin API   │
   │  (OIDC/SAML)│                                        │  (Mgmt)      │
   └──────┬──────┘                                        └──────────────┘
          │
   ┌──────┴──────────────────────────────────────────────────────────┐
   │                         Core Services                           │
   │  ┌───────────┐  ┌──────────────┐  ┌──────────┐  ┌───────────┐  │
   │  │ AuthN     │  │ Session Mgr  │  │ Token    │  │  MFA      │  │
   │  │ Service   │  │              │  │ Service  │  │  Service  │  │
   │  └─────┬─────┘  └──────┬───────┘  └────┬─────┘  └─────┬─────┘  │
   │        │               │               │              │         │
   │  ┌─────▼─────────────────────────────────────────────▼───────┐ │
   │  │              Redis Cluster (Sessions, Rate Limits,         │ │
   │  │              Token Revocation Bloom Filter, MFA Attempts)  │ │
   │  └─────┬─────────────────────────────────────────────────────┘ │
   └─────────\────────────────────────────────────────────────────────┘
              \
       ┌───────▼──────────────────────────────────────────────────────┐
       │                  Persistent Storage Tier                      │
       │  ┌──────────────┐  ┌──────────────┐  ┌───────────────────┐  │
       │  │ Users DB      │  │ Tenants DB   │  │ Refresh Tokens DB  │  │
       │  │ (Cassandra    │  │ (PostgreSQL) │  │ (Cassandra)        │  │
       │  │  — 1B users)  │  │              │  │                    │  │
       │  └──────────────┘  └──────────────┘  └───────────────────┘  │
       └──────────────────────────────────────────────────────────────┘
              │
       ┌──────▼──────────────────────────────────────────────────────┐
       │  Audit & Security                                           │
       │  ┌──────────────┐  ┌──────────────┐  ┌──────────────────┐  │
       │  │ Audit Log     │  │ ATO Detector │  │ HSM (AWS         │  │
       │  │ (Kafka→S3     │  │ (ML model    │  │ CloudHSM —       │  │
       │  │  append-only) │  │  + rules)    │  │ signing keys)    │  │
       │  └──────────────┘  └──────────────┘  └──────────────────┘  │
       └─────────────────────────────────────────────────────────────┘
```

---

## Step 4: Authentication Flow (Deep Dive)

### Username/Password Authentication Flow

```
1. Client → POST /oauth/token (password grant) or → GET /authorize (code flow)

2. AuthN Service:
   a. Validate tenant exists + is active (Redis cache → PostgreSQL fallback)
   b. Rate limit check: per-IP (Redis sliding window, limit 5 failures/min)
                        per-user (Redis sliding window, limit 10 failures/15min)
   c. Load user record (Cassandra, partition key = email+tenantId)
   d. Verify password: bcrypt compare (cost factor 12)
      → bcrypt is intentionally slow — ~100ms per hash — limits brute force
   e. Check if MFA required (tenant policy or user-level)
      → If yes: return mfa_token (short-lived JWT), pause flow
   f. MFA verification (TOTP/SMS/WebAuthn)
   g. Issue tokens (see Token Service)
   h. Create session record
   i. Publish auth.success event to Kafka (async audit log)

3. On failure:
   a. Increment failure counter (Redis)
   b. If threshold exceeded: lock account (15-min soft lock; admin unlock for hard lock)
   c. Publish auth.failure event to ATO Detector
   d. Return 401 (never 404 — don't reveal user existence)
```

### SAML SSO Flow (Service Provider role)

```
1. User → Application (SP)
2. SP → Redirect to our /authorize with tenant SAML config
3. Our platform → Redirect to Enterprise IdP (Okta, Azure AD, ADFS) with SAMLRequest
4. User authenticates at Enterprise IdP
5. Enterprise IdP → POST /saml/acs with SAMLResponse (XML assertion)
6. Our platform:
   a. Validate SAMLResponse signature (using IdP's cert from tenant config)
   b. Validate assertion: audience, conditions, timestamps, sessionIndex
   c. Map SAML attributes to user profile (JIT provisioning if user doesn't exist)
   d. Issue our tokens (OIDC access/refresh/ID tokens)
   e. Redirect to SP callback URL with authorization code
7. SP → POST /oauth/token to exchange code for tokens
```

---

## Step 5: Token Architecture

### Access Token (JWT, short-lived)

```json
{
  "iss": "https://auth.platform.com",
  "sub": "user_uuid",
  "aud": "api.customer-app.com",
  "exp": 1800000000,   // 15 minutes from now
  "iat": 1799999100,
  "jti": "unique-token-id",
  "tenant_id": "tenant_uuid",
  "scope": "openid email profile",
  "amr": ["pwd", "otp"],  // authentication methods
  "acr": "aal2"           // authenticator assurance level
}
```

Signed with **RS256** using private key stored in HSM. Public keys published at `/jwks.json`. Resource servers validate offline (no network call). **Expiry: 15 minutes.**

### Refresh Token (Opaque, long-lived)

- Random 256-bit token stored as SHA-256 hash in Cassandra.
- One-time use: every refresh rotates the token.
- **Refresh Token Rotation:** Old token invalidated on use. If old token is presented again → assume theft → revoke entire token family (all refresh tokens for that session).
- **Refresh token family:** All tokens in a session chain share a `family_id`. Theft detected → revoke all tokens with same `family_id`.
- **Expiry:** 30 days (rolling, reset on each use). Absolute max: 90 days.

### Token Revocation

Challenge: JWTs are stateless (no DB call). How to revoke before expiry?

- **Access tokens (15 min):** Accept the risk — a revoked access token is valid for up to 15 min. Short window limits damage.
- **Refresh tokens:** Stored in DB; immediate revocation possible.
- **Emergency revocation (logout-all, account compromise):** Add `user_jti` to a Redis bloom filter. Resource servers check bloom filter on every request. False positive rate 0.001%. On bloom filter hit: do DB lookup to confirm. Bloom filter auto-clears after 15 minutes (access token TTL).
- **Tenant-level revocation:** Rotate tenant's signing key → all existing JWTs invalid immediately.

---

## Step 6: Session Management

### Session Record (Redis)

```
Key:   session:{sessionId}
Type:  Redis Hash
TTL:   Sliding window: reset TTL on each activity (via EXPIRE command)
       Absolute max: 8 hours for high-security tenants, 30 days for "remember me"

Fields:
  userId:         "user_uuid"
  tenantId:       "tenant_uuid"
  createdAt:      unix timestamp
  lastActivityAt: unix timestamp
  deviceId:       "fingerprint hash"
  ipAddress:      "1.2.3.4"
  amr:            "pwd,otp"  (auth methods used)
  absoluteExpiry: unix timestamp (never extend beyond this)
```

### Concurrent Session Limits

Tenant policy: max 5 concurrent sessions per user. On 6th login:
- Option A (oldest-out): revoke oldest session.
- Option B (reject): return 429 with message "Maximum sessions reached."

Implemented via Redis Sorted Set: `user_sessions:{userId}` → members = sessionIds, score = createdAt. On new session: ZADD + ZCARD check. If > limit: ZPOPMIN to remove oldest.

---

## Step 7: MFA Architecture

### TOTP (Time-Based OTP — RFC 6238)

```
Enrollment:
  1. Generate 160-bit secret (CSPRNG)
  2. Encrypt with AES-256-GCM using tenant's encryption key (from KMS)
  3. Store encrypted secret in Cassandra
  4. Return secret as otpauth:// URI (user scans QR)

Verification:
  1. Fetch encrypted secret from Cassandra
  2. Decrypt via KMS
  3. Compute TOTP for current timestamp ±30s window (allow clock drift)
  4. Compare with user-provided code (constant-time comparison to prevent timing attacks)
  5. Check replay: store used codes in Redis (30+30s = 60s TTL)
```

### WebAuthn / FIDO2

WebAuthn eliminates phishing (key is bound to origin):
- **Registration:** Browser generates public/private key pair. Public key stored in DB. Private key never leaves device.
- **Authentication:** Challenge signed by private key. Server verifies with stored public key. No shared secret transmitted.
- **Resident keys:** Passkey flow — credential stored on device, enables passwordless.

### SMS OTP

- Generate 6-digit OTP (CSPRNG, not predictable).
- Store hash(OTP) in Redis with 10-minute TTL and 3-attempt limit.
- Send via SMS gateway (Twilio, AWS SNS).
- On verify: hash match + check attempt count + check TTL.
- **Vulnerabilities:** SIM swapping, SS7 attacks. Recommend TOTP or WebAuthn over SMS for security-critical tenants. Offer as fallback only.

---

## Step 8: Account Takeover Detection

### Real-Time Detection Rules

Applied synchronously during login (before issuing tokens):

| Signal | Action |
|--------|--------|
| 5+ failed logins in 15 min (same user) | Soft lock account, challenge MFA |
| Login from new country + new device | Step-up MFA challenge |
| Geo-velocity impossible (login from NYC then Tokyo 5 min later) | Block + notify user |
| Credential stuffing pattern (100+ unique users, same IP, all failing) | IP-block for 1 hour |
| Known breach credential (HaveIBeenPwned API check on login) | Force password reset |

### ML-Based Anomaly Detection (Async)

- Publish all auth events to Kafka.
- Flink consumer computes features: login time, device fingerprint, location, session duration, request cadence.
- Online ML model (Isolation Forest or behavioral biometrics): risk score 0–100.
- High risk score → notify via email + flag in admin dashboard.
- Does not block synchronously (avoid false positives on legitimate travel).

### Device Fingerprinting

Client SDK collects: browser/OS/screen resolution/timezone/language/fonts → SHA-256 hash. Server tracks known device fingerprints per user. New fingerprint = "new device" signal. Stored in Redis (TTL 90 days, LRU eviction).

---

## Step 9: Rate Limiting Per Tenant

### Layered Rate Limits

```
Layer 1 — Global IP rate limit (WAF):
  Cloudflare WAF: 100 req/sec per IP (blocking at edge, before hitting origin)

Layer 2 — Per-IP rate limit (Ingress):
  Redis sliding window: 20 auth requests/sec per IP
  → HTTP 429 with Retry-After header

Layer 3 — Per-user rate limit:
  Redis: 10 failed logins per user per 15 minutes
  → Account soft-lock

Layer 4 — Per-tenant rate limit:
  Redis: tenant-specific quota (based on plan tier)
  Free tier: 100 auth/sec total
  Enterprise: negotiated (e.g., 10K auth/sec)
  → HTTP 429 with tenant-specific message
```

### Redis Sliding Window Counter (Token Bucket Alternative)

```
FUNCTION rateCheck(key, limit, windowSeconds):
  now = unix_timestamp_ms()
  windowStart = now - (windowSeconds * 1000)
  
  MULTI
    ZREMRANGEBYSCORE key 0 windowStart       -- remove expired entries
    ZADD key now now                          -- add current request
    ZCARD key                                 -- count requests in window
    EXPIRE key windowSeconds                  -- auto-cleanup
  EXEC
  
  count = result[2]
  RETURN count <= limit
```

---

## Step 10: Audit Logging

### Requirements

- Every auth event logged: success, failure, MFA challenge, token issuance, revocation.
- Immutable: no deletes or updates. Append-only.
- Tamper-evident: cryptographic chaining (each log entry contains hash of previous entry).
- Accessible: queryable by security team and customers via Admin API.
- Retention: 7 years (SOC 2, ISO 27001 requirement). GDPR: pseudonymize after deletion request.

### Architecture

```
AuthN Service → Kafka topic (auth.events, RF=3, retention=7d)
                    ↓
              Log Consumer (Flink)
                    ↓
          ┌─────────┴──────────────┐
          │                        │
    Elasticsearch              S3 Glacier
    (30-day hot log,            (cold archive,
     searchable by              7-year retention,
     userId/tenantId/IP)        Parquet format)
```

**Cryptographic chaining:** Each log entry stored with `prev_hash = SHA-256(previous_entry)`. Any tampering breaks the chain. Customers can verify integrity by recomputing hashes.

**GDPR pseudonymization:** On user deletion request → replace `userId` and `email` in audit logs with `DELETED_{sha256(userId)}`. Auth events remain for security analysis; PII is removed.

---

## Step 11: GDPR Data Deletion

### Right to Erasure — 30-Day SLA

```
DELETE /api/v2/users/{userId} triggers:

Immediate (synchronous):
  - Soft delete user record (status=deleted, email=deleted_{hash})
  - Revoke all active sessions (Redis DEL)
  - Revoke all refresh tokens (Cassandra status=revoked)
  - Prevent new logins (auth fails early)

Async (within 24 hours):
  - Delete user from Cassandra users table
  - Delete MFA secrets from Cassandra
  - Delete device fingerprints from Redis
  - Purge from all caches

Async (within 30 days):
  - Pseudonymize audit logs in Elasticsearch (replace PII with hash)
  - Purge from cold S3 archive (object deletion + Glacier restore + delete)
  - Notify tenant via webhook: { userId, status: "erased", completedAt }

Verification:
  - GDPR deletion job generates deletion certificate
  - Stored in immutable erasure log (ironically, never deleted — but contains no PII)
```

---

## Step 12: Multi-Region High Availability

### Active-Active for Authentication

Auth is latency-sensitive (P99 < 200ms). Users in EU must not traverse to US.

```
NA Region                          EU Region
┌────────────────────┐            ┌────────────────────┐
│  Auth API          │            │  Auth API          │
│  Redis Cluster     │            │  Redis Cluster     │
│  (sessions,        │◄──────────►│  (sessions,        │
│   rate limits)     │ (async sync)│   rate limits)     │
│  Cassandra Local   │            │  Cassandra Local   │
└────────────────────┘            └────────────────────┘
          │                                │
          └──────────────┬─────────────────┘
                         │
                  PostgreSQL (Tenants, config)
                  Aurora Global (active-passive)
                  — writes to NA primary, replicated to EU
```

**Sessions:** Stored in regional Redis. Cross-region session sharing via async replication (eventual). SSO sessions replicated within 200ms — acceptable for web use case.

**Signing Keys:** Same key pair used globally. Private key in CloudHSM in each region (key material replicated). Key rotation: new key added to JWKS; old key remains for 15 min (access token TTL); then removed.

---

## Step 13: Scale & Hardening (RANCS — S)

### Top Bottlenecks

| Component | Issue | Solution |
|-----------|-------|---------|
| bcrypt on login | CPU-intensive (~100ms) | Worker thread pool; horizontal scaling |
| Redis session reads | 500K QPS | Redis Cluster with 10+ shards; read replicas |
| Cassandra user lookup | Key hotspot on popular users | Wide partition key (email+tenantId); RF=3 |
| SAML assertion validation | XML parsing CPU | Pre-parse and cache tenant SAML config |
| Token revocation bloom filter | Memory growth | Bounded by 15-min TTL; rebuild from DB on restart |
| Audit log write | 500M events/day | Kafka absorbs spikes; batch writes to S3 |

### Failure Scenarios

1. **Redis cluster failure:** Fall back to DB for session validation. Latency degrades from <5ms to ~50ms. Rate limiting temporarily disabled (fail open) — risk of higher auth volume temporarily.
2. **HSM unavailable:** Use backup HSM (each region has 2 HSMs). Token signing fails if both down → degraded auth. Mitigation: software key as emergency fallback (with alert).
3. **Cassandra node failure:** Cassandra handles automatically with RF=3, quorum reads. Up to 1 node failure per datacenter is transparent.
4. **Region failure:** Route 53 failover within 30 seconds. Sessions from failed region are lost (users re-auth). Refresh tokens in Cassandra survive if multi-region replicated.

---

## Step 14: Trade-off Summary

| Decision | Choice | Trade-off |
|----------|--------|-----------|
| Access token lifetime | 15 minutes (short) | Frequent refresh token calls vs. smaller revocation blast radius |
| Refresh token strategy | Rotation with family revocation | Prevents token theft; breaks concurrent tab usage (mitigate with grace period) |
| bcrypt cost factor | 12 (~100ms) | Security vs. login latency — worth it for auth |
| Session storage | Redis (not JWT) | Instant revocation; requires Redis HA; sessions lost on Redis failure |
| Bloom filter for revocation | In-memory per process | Fast; false positives (rare); rebuilt on restart |
| MFA via SMS | Supported but discouraged | Accessibility vs. SIM-swap risk — offer TOTP/WebAuthn as primary |
| SAML | Supported for enterprise | Complex XML security; kept for compatibility with enterprise IdPs |

---

## Interview Self-Assessment Checklist

- [ ] Explained the full authentication flow including rate limiting
- [ ] Justified access token lifetime and stateless validation
- [ ] Designed refresh token rotation with theft detection
- [ ] Described MFA options and TOTP implementation
- [ ] Addressed SAML SSO flow end-to-end
- [ ] Designed session management with concurrent session limits
- [ ] Explained ATO detection (rules + ML)
- [ ] Designed rate limiting at multiple layers
- [ ] Addressed GDPR deletion requirements with specific timeline
- [ ] Designed multi-region HA for 99.999% availability

**Score: /10 — Target: 8+ for Staff/Principal Engineer level**

---

*Next: [Day 60 — Graduation & What's Next](./day-60.md)*
