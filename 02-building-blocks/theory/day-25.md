# Day 25 — Authentication, Authorization & OAuth 2.0

## Key Concepts

### Authentication vs Authorization

| Term | Question | Example |
|------|----------|---------|
| **AuthN (Authentication)** | Who are you? | Username/password, biometric |
| **AuthZ (Authorization)** | What can you do? | RBAC, permissions |

### JWT (JSON Web Token)

```
Header.Payload.Signature
eyJhbGciOiJSUzI1NiJ9.eyJ1c2VySWQiOiIxMjMiLCJleHAiOjE3MH0.sig

Header: { "alg": "RS256" }
Payload: { "userId": "123", "roles": ["admin"], "exp": 1700000000 }
Signature: RSA-SHA256(base64(header) + "." + base64(payload), privateKey)
```

**Verification:** Any service can verify without calling auth server (using public key).
**Revocation problem:** JWT valid until expiry. Revoke by: short expiry (15min) + refresh token.

### OAuth 2.0 Flows

**Authorization Code Flow (web apps):**
```
1. User → App: "Login with Google"
2. App → Google: redirect to /authorize?client_id=...&scope=email
3. Google → User: "App wants email access"
4. User approves → Google → App: redirect with code
5. App → Google: POST /token with code → gets access_token + refresh_token
6. App → API: requests with Authorization: Bearer {access_token}
```

**Client Credentials Flow (service-to-service):**
```
ServiceA → AuthServer: POST /token client_id=X&client_secret=Y&grant_type=client_credentials
AuthServer → ServiceA: access_token
ServiceA → ServiceB: Bearer token
```

### RBAC vs ABAC

| Model | Description | Use When |
|-------|-------------|---------|
| **RBAC** | Role-based: user has roles, roles have permissions | Simple, most web apps |
| **ABAC** | Attribute-based: policy on user + resource + environment attributes | Complex, fine-grained (AWS IAM) |

### SSO (Single Sign-On)
One login, access to multiple services.

**SAML 2.0:** XML-based, enterprise (Okta, ADFS). Used for: corporate apps.
**OIDC (OpenID Connect):** OAuth 2.0 + identity layer (id_token). Used for: consumer apps (Google, GitHub login).

## Trade-offs

| Decision | Pros | Cons |
|----------|------|------|
| JWT (stateless) | No server lookup, scalable | Can't revoke before expiry |
| Session tokens (stateful) | Instant revocation | Redis/session store dependency |
| Short JWT + refresh token | Best of both | More complex |
| RBAC | Simple | Coarse-grained |
| ABAC | Fine-grained | Complex policies, slow eval |

## Real-World Examples

- **Google**: OAuth 2.0 + OIDC for "Sign in with Google"
- **AWS**: IAM uses ABAC (conditions on resources, tags)
- **GitHub**: OAuth apps + GitHub Apps + fine-grained PATs
- **Stripe**: API keys (effectively bearer tokens) + webhook signatures

## FAANG Interview Tips

- Always mention HTTPS — JWT over HTTP = no security
- Token refresh: access token (15min TTL) + refresh token (30 days TTL, stored in httpOnly cookie)
- Service-to-service: mTLS or client_credentials grant — not user-facing OAuth
- Mention token storage: localStorage is XSS-vulnerable; httpOnly cookie is better

## Practice Questions

1. Explain the OAuth 2.0 Authorization Code flow step by step.
2. What is the JWT revocation problem? How do you solve it?
3. Design an authentication system for a multi-tenant SaaS app.
4. Compare RBAC and ABAC. When would you use each?
5. How does SSO work? Explain using OIDC.
