# Security Cheatsheet

## OWASP Top 10 One-Liners (2021)

| # | Vulnerability | One-liner Defense |
|---|--------------|------------------|
| A01 | **Broken Access Control** | Deny by default; check auth on every request server-side; never trust client-supplied roles |
| A02 | **Cryptographic Failures** | Encrypt data in transit (TLS 1.2+) and at rest; never store plaintext secrets or passwords |
| A03 | **Injection** | Parameterized queries / prepared statements; validate and sanitize all input |
| A04 | **Insecure Design** | Threat model early; defense-in-depth; principle of least privilege |
| A05 | **Security Misconfiguration** | Disable defaults; remove unused features; automate config hardening; patch promptly |
| A06 | **Vulnerable Components** | Pin dependencies; scan with Dependabot/Snyk; maintain SBOM |
| A07 | **Auth & Session Failures** | Enforce MFA; rotate tokens; short session lifetime; secure cookie flags |
| A08 | **Software Integrity Failures** | Verify signatures on artifacts; secure CI/CD pipeline; SRI hashes for CDN resources |
| A09 | **Logging & Monitoring Failures** | Log all auth events; alert on anomalies; never log credentials; centralize logs |
| A10 | **SSRF** | Allowlist outbound destinations; disable unnecessary URL schemes; block metadata IPs (169.254.x.x) |

## JWT Structure + Verification Steps

### Structure
```
header.payload.signature

Header (base64url): {"alg":"RS256","typ":"JWT"}
Payload (base64url): {"sub":"user123","iat":1735689600,"exp":1735693200,"roles":["admin"]}
Signature: RSASHA256(base64url(header) + "." + base64url(payload), privateKey)
```

### Verification Steps
```
1. Split token into header.payload.signature
2. Verify alg in header matches expected algorithm (reject "none" algorithm!)
3. Decode header + payload (base64url decode)
4. Verify signature using public key / secret
5. Check exp (expiry) — reject if current time > exp
6. Check iat (issued-at) — reject if unreasonably old
7. Check iss (issuer) — must match expected issuer
8. Check aud (audience) — must include this service
9. Extract claims (sub, roles, etc.) — now trusted
```

**Never:** Store JWTs in localStorage (XSS risk). Prefer HttpOnly cookies.
**Never:** Accept "alg":"none" — always whitelist allowed algorithms.

## OAuth 2.0 Flows At-a-Glance

| Flow | Use Case | Steps |
|------|---------|-------|
| **Authorization Code** | Web app with backend | Redirect → Auth server → Code → Exchange code for token (server-side) |
| **Auth Code + PKCE** | SPA / mobile app | Same as above + code_verifier/code_challenge; no client secret |
| **Client Credentials** | Service-to-service (M2M) | Client sends client_id + secret → receives access token directly |
| **Device Code** | Smart TV, CLI | Device polls auth server; user authorizes on separate device |
| **Implicit** (deprecated) | Old SPAs | Token in URL fragment; avoid — use PKCE instead |
| **Resource Owner Password** (deprecated) | First-party only | User sends credentials directly; avoid — breaks SSO |

### Authorization Code + PKCE Flow
```
Client generates: code_verifier (random), code_challenge = base64url(SHA256(code_verifier))
    ↓
Client → Auth Server: GET /authorize?response_type=code&code_challenge=...&code_challenge_method=S256
    ↓ user authenticates + consents
Auth Server → Client: redirect with ?code=AUTH_CODE
    ↓
Client → Auth Server: POST /token {code, code_verifier, client_id}
    ↓ server verifies SHA256(code_verifier) == code_challenge
Auth Server → Client: {access_token, refresh_token, expires_in}
```

## RBAC vs ABAC vs ReBAC

| Model | Full Name | How Authorization Works | Example |
|-------|-----------|------------------------|---------|
| **RBAC** | Role-Based Access Control | User has role → role has permissions | `Admin` can DELETE; `Viewer` can only GET |
| **ABAC** | Attribute-Based Access Control | Policy evaluates user+resource+env attributes | `department=HR AND resource.sensitivity<=MEDIUM AND time=business_hours → ALLOW` |
| **ReBAC** | Relationship-Based Access Control | Permission derived from graph of relationships | Google Zanzibar: user owns doc → can share → shareee can edit |

| Criteria | RBAC | ABAC | ReBAC |
|---------|------|------|-------|
| **Simplicity** | High | Low | Medium |
| **Flexibility** | Low | High | High (for graph data) |
| **Performance** | Fast (role lookup) | Slower (policy eval) | Depends on graph traversal |
| **Best for** | SaaS with fixed roles | Enterprise policy, compliance | Collaboration tools (Drive, Notion) |
| **Tools** | Casbin, AWS IAM roles | OPA, Cedar, AWS IAM policies | Google Zanzibar, SpiceDB, Ory Keto |

## Encryption: At Rest vs In Transit

| Aspect | At Rest | In Transit |
|--------|---------|-----------|
| **Goal** | Protect data if storage media stolen | Protect data from eavesdropping/MITM |
| **Mechanism** | AES-256-GCM (symmetric), disk/volume encryption, column encryption | TLS 1.2+ (asymmetric handshake + symmetric session) |
| **Tools** | AWS KMS, Azure Key Vault, LUKS, Transparent Data Encryption (TDE) | TLS certificates (Let's Encrypt, ACM), mutual TLS (mTLS) |
| **Key management** | Envelope encryption (DEK encrypted by KEK) | Certificate rotation, OCSP/CRL, certificate pinning |
| **Risk if skipped** | Data breach from stolen disk/backup | Man-in-the-middle, credential theft |

### Envelope Encryption Pattern
```
Data → encrypted with DEK (Data Encryption Key, AES-256)
DEK → encrypted with KEK (Key Encryption Key, stored in KMS)
Store: encrypted_data + encrypted_DEK together
Decrypt: KMS decrypts DEK → DEK decrypts data
```

## Password Hashing: bcrypt vs Argon2 vs PBKDF2

| Algorithm | Type | Cost Factor | Memory Hard? | Recommended Use |
|-----------|------|-------------|-------------|-----------------|
| **bcrypt** | Adaptive hash | Work factor (2^N rounds) | No | Default choice for most apps; well-supported |
| **Argon2id** | Memory-hard KDF | time, memory, parallelism params | Yes | Best choice — OWASP #1 recommendation |
| **PBKDF2** | Iterated HMAC | Iteration count | No | FIPS-compliant environments; less resistant to GPU attacks |
| **scrypt** | Memory-hard KDF | N, r, p params | Yes | Good alternative to Argon2 |
| **MD5/SHA-1** | Fast hash | None | No | NEVER for passwords — GPU-crackable in seconds |

**Argon2id recommended params (2024):** memory=64MB, iterations=3, parallelism=4

## SQL Injection Prevention

```sql
-- VULNERABLE:
query = "SELECT * FROM users WHERE email = '" + userInput + "'"

-- SAFE (parameterized / prepared statement):
cmd.CommandText = "SELECT * FROM users WHERE email = @email";
cmd.Parameters.AddWithValue("@email", userInput);  -- .NET

-- Also safe: ORM queries (EF Core, Dapper with params), stored procedures with params
```

**Defense in depth:**
1. Parameterized queries (primary defense)
2. Stored procedures (secondary)
3. Input validation (allowlist, not just blocklist)
4. Principle of least privilege (DB user has minimal permissions)
5. WAF (last resort, not primary defense)

## CSRF Mitigations

| Mitigation | How | Notes |
|-----------|-----|-------|
| **SameSite cookie** | `SameSite=Strict` or `SameSite=Lax` | Best default; blocks cookie from cross-site requests |
| **CSRF token** | Server generates token in form/header; validates on POST | Classic defense; token in hidden field or X-CSRF-Token header |
| **Double-submit cookie** | Cookie + matching request param; server compares | Stateless CSRF protection |
| **Custom request header** | `X-Requested-With: XMLHttpRequest` | CORS blocks cross-origin from setting custom headers |
| **Origin / Referer check** | Validate Origin header server-side | Fallback; Referer can be stripped |

## XSS Mitigations

| Type | Attack | Mitigation |
|------|--------|-----------|
| **Stored XSS** | Malicious script saved to DB, served to all users | Sanitize output on render (not just on input); use HTML encoding |
| **Reflected XSS** | Script in URL parameter reflected in response | Never reflect unencoded user input; CSP |
| **DOM-based XSS** | Client-side script inserts untrusted data into DOM | Avoid `innerHTML`, `document.write`; use `textContent` |

**Key mitigations:**
- **Output encoding** — HTML-encode, URL-encode, JS-encode based on context
- **Content-Security-Policy** — `default-src 'self'; script-src 'nonce-{random}'`
- **HttpOnly cookies** — JS cannot access session tokens even if XSS occurs
- **Framework defaults** — React, Angular auto-escape; don't bypass with `dangerouslySetInnerHTML`

## Secrets Management

| Tool | Type | Key Features | Use When |
|------|------|-------------|----------|
| **HashiCorp Vault** | Self-hosted / HCP Vault | Dynamic secrets, secret leasing, audit log, PKI CA | Full control needed, complex policies |
| **AWS Secrets Manager** | Managed | Auto-rotation, Lambda integration, cross-account | AWS-native stack |
| **AWS SSM Parameter Store** | Managed | Cheaper, simpler; SecureString via KMS | Simple key-value secrets on AWS |
| **Azure Key Vault** | Managed | Keys, secrets, certs; HSM-backed | Azure-native stack |
| **GCP Secret Manager** | Managed | Versioning, regional replication | GCP-native stack |
| **Doppler / Infisical** | SaaS | Multi-cloud, developer-friendly, env sync | Startup / cross-cloud teams |

**Never:**
- Hardcode secrets in source code or Dockerfiles
- Store secrets in environment variables baked into container images
- Commit `.env` files to git (use `.gitignore` + git-secrets scanner)
- Log secrets (scrub headers, mask in log pipelines)

**Best practice flow:**
```
Developer → secret stored in Vault / Secrets Manager
CI/CD pipeline → fetches secret at deploy time (never stored in artifact)
App at runtime → fetches secret via SDK with short-lived IAM role / service account
Secret rotated → old versions remain accessible briefly for zero-downtime rotation
```
