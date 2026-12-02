# Security Policy

Please report vulnerabilities privately through GitHub's
[private vulnerability reporting](https://github.com/saneag/commercial-review-be/security/advisories/new).
Do not open public issues for security problems.

## Built-in protections

- Rate limiting per client IP (10/min on login, register and password reset; 60/min on refresh;
  300/min elsewhere) and account lockout after 5 failed logins for 15 minutes.
- Password reset: 6-digit random code stored as an HMAC, bound to the account email,
  invalidated after 5 wrong attempts; forgot/reset-password never reveal whether an
  email is registered. A successful reset revokes all refresh tokens.
- `POST /api/users/change-password` (authenticated, 10/min): the current password is checked
  like a login (wrong answers count toward lockout; locked-out accounts get the same
  message), then all refresh tokens are revoked and a fresh pair is set for the caller.
- The account email is immutable (`PUT /api/users/edit` ignores it) and unique
  case-insensitively through a unique index on `NormalizedEmail`.
- Refresh tokens are stored hashed (SHA-256). The refresh cookie is `SameSite=Strict`,
  the access cookie `Lax`; both are `HttpOnly` and `Secure` behind HTTPS.
- CSRF: cookie-authenticated writes are rejected (403) unless `Origin`/`Referer` matches
  the request host or `Cors:AllowedOrigins`.
- CORS is disabled unless `Cors:AllowedOrigins` is configured; never `AllowAnyOrigin`.
- Uploads: JPG/PNG/WebP only, signature checked against the extension, 5 MB each;
  served with `nosniff`, `inline` and `Content-Security-Policy: default-src 'none'; sandbox`.
- Responses carry `X-Content-Type-Options`, `X-Frame-Options: DENY` and a strict
  `Referrer-Policy`; HSTS is enabled outside Development.
- Public user lookup (`GET /api/users/{id}`) omits email; the user list and performance
  logs require admin and super-admin roles.
- The API runs as a non-root container user and refuses to start outside Development
  with a JWT signing key shorter than 32 bytes.

See `DEPLOYMENT.md` for the related configuration keys.
