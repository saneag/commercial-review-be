# Commercial Review on the home server

The backend now lives at the repository root. It uses ASP.NET Core 11, PostgreSQL
and local image files. SQL Server migrations remain in `legacy-sqlserver-migrations/`
for reference; new deployments use the PostgreSQL migrations under `src/`.
The deployment starts empty and does not import or seed demo data.

## Deploy changes

Commit and push both repositories, then run this on Ubuntu:

```sh
~/bin/start-commercial-review
```

This pulls both repositories with `--ff-only`, refuses tracked local changes,
builds images before stopping the app, runs migrations, uses the fixed loopback
ports 5006 (frontend) and 5007 (API), exits with an error naming any busy port instead of choosing another, checks database health, and prints a temporary HTTPS URL.
The Cloudflare URL changes when deployed. After a server reboot run the launcher
again to restore the transient tunnel. The installed wrapper calls the checkout's
launcher so future script changes take effect.

Tunnel creation can retry automatically after a Cloudflare API timeout. The
launcher waits up to 120 seconds and follows the current service invocation to
find its website URL. DNS caches can take a few more minutes to see a new name.
First builds on the server's mechanical disk are slow; cached builds reuse the
dependency layers. Database connection timeouts and pool limits can be set in
the private connection string (`Timeout=60;Command Timeout=120;Maximum Pool Size=10`).

## Version

The launcher exports `BACKEND_GIT_COMMIT`, `FRONTEND_GIT_COMMIT` and `BUILT_AT`
(UTC) as compose build args, which become `GIT_COMMIT`/`BUILT_AT` in each image.
`GET /version` (also `/api/version` through the frontend) returns anonymous JSON
`{commit, builtAt, environment}`; the frontend shows both at `/version`.

## Files and services

- Backend: `/home/alex/commercial-review/commercial-review-be`
- Frontend sibling: `/home/alex/commercial-review/ComercialReview`
- Compose project: `commercial-review`; external Docker network: `home-apps`
- API alias: `commercial-review-api:8080`; frontend proxies `/api` and `/uploads`.
- Dedicated host databases: `commercial-review-prod` and `commercial-review-dev`.
- Server `.env`: production connection string and random JWT signing secret.
- Private database settings: `~/.config/home-apps/commercial-review/databases.json`.
- Persistent images: `commercial-review_uploads_data` at `/app/uploads`.
- Persistent ASP.NET protection keys: `commercial-review_data_protection` at
  `/app/data-protection-keys` (`DataProtection__KeysPath`).
- Tunnel: `commercial-review-tunnel.service`.

Never commit `.env`, private database settings, uploaded user files or dumps.
Do not use `docker compose down -v`: it deletes uploaded files and protection keys.
Production database access is limited to the Docker subnet; development access
is allowed from LAN/localhost. Development credentials remain on the server.

## Security configuration

The API container runs as the non-root `app` user (UID 1654). The `uploads_data`
and `data_protection` volumes must be writable by that UID. New volumes inherit
the ownership set in the image; volumes created by an older root-run image need
a one-off fix before the first deploy of this version:

```sh
sudo docker compose run --rm --no-deps --user root --entrypoint chown api \
  -R 1654:1654 /app/uploads /app/data-protection-keys
```

Existing protection keys keep working: the `data_protection` volume is now mounted
at `/app/data-protection-keys` instead of `/root/.aspnet/DataProtection-Keys`.
The `migrate` service receives only `ConnectionStrings__DefaultConnection` (and
`ASPNETCORE_ENVIRONMENT`) from `.env`; it no longer sees the JWT key or SMTP secrets.

| Setting (env var) | Purpose |
| --- | --- |
| `JwtTokenSettings__SymmetricSecurityKey` | Required outside Development, at least 32 bytes. The API refuses to start otherwise. |
| `Cors__AllowedOrigins__0`, `__1`, ... | Unset by default: CORS is off because the API is same-origin behind the Next proxy. When set, only these origins get CORS and pass the CSRF origin check. |
| `ForwardedHeaders__KnownProxies__0`, ... | IPs or CIDR ranges trusted for `X-Forwarded-For/Proto/Host`. Default: loopback, `10.0.0.0/8`, `172.16.0.0/12`, `192.168.0.0/16`. Rate limiting, secure cookies and the CSRF host check rely on these headers, so list only real proxies. |
| `AllowedHosts` | Semicolon-separated host filter. `appsettings.json` keeps `*`; override with the public host name, for example `AllowedHosts=app.example.com;commercial-review-api`. |
| `DataProtection__KeysPath` | Directory for data protection keys (set to `/app/data-protection-keys` in the image). |

TLS ends at the reverse proxy, so the API does not redirect to HTTPS. Outside
Development it sends HSTS, and auth cookies are `Secure` when the trusted
forwarded scheme is `https`.

Behavior to know about on deploy:

- Rate limits per client IP: 10 requests/minute on login, register, forgot-password,
  reset-password and verify-reset-code; 60/minute on refresh-token; 300 requests/minute
  for everything else except `/health`. Excess requests get `429`.
- Five failed logins lock an account for 15 minutes (same "Bad credentials" answer).
- Cookie-authenticated `POST/PUT/PATCH/DELETE` requests must carry an `Origin` (or `Referer`)
  matching the request host (`X-Forwarded-Host` from a trusted proxy) or `Cors:AllowedOrigins`;
  otherwise the API answers `403`. The Next proxy forwards both headers.
- Refresh tokens are stored as SHA-256 hashes. Deploying this version signs every user
  out once (existing refresh tokens no longer match); access tokens expire on their own.
- Migration `HardenResetCodes` adds `ResetPasswordCodes.FailedAttempts` and deletes pending
  reset codes (codes are now stored hashed). The deploy launcher applies it through the
  `migrate` service.
- Migration `EnforceUniqueEmail` makes the `EmailIndex` on `AspNetUsers.NormalizedEmail`
  unique. It fails if two accounts share an email ignoring case; check first with
  `SELECT "NormalizedEmail", count(*) FROM "AspNetUsers" GROUP BY 1 HAVING count(*) > 1;`.
- `POST /api/users/change-password` shares the 10/minute limit and revokes the user's other
  sessions; the email can no longer be changed through `PUT /api/users/edit`.
- Uploads accept JPG, PNG and WebP up to 5 MB each (30 MB per request) and are served
  with `nosniff`, `Content-Disposition: inline` and a sandboxing CSP.

## Check and troubleshoot

```sh
cd ~/commercial-review/commercial-review-be
sudo docker compose ps
sudo docker compose logs --tail=80 api migrate frontend
sudo systemctl status commercial-review-tunnel
```

`/health` checks the API's database connection; `/api/businesses` returns the
business list; `/api/users/identity` should return 401 without a token.
Read the current tunnel invocation's URL (avoids stale URLs):

```sh
RUN=$(sudo systemctl show commercial-review-tunnel --property=InvocationID --value)
sudo journalctl --no-pager -o cat "_SYSTEMD_INVOCATION_ID=$RUN"
```

Email password reset requires SMTP settings in server `.env` using
`EmailSettings__MailServer`, `EmailSettings__MailPort`, `EmailSettings__Sender`,
`EmailSettings__SenderName` and `EmailSettings__Password`. Set `EmailSettings__WebUrl` to the
public frontend origin so emails show the logo and a button back to the app. Port 465 uses implicit TLS and any
other port (for example 587) uses STARTTLS. Production uses a Gmail account with an app
password (`smtp.gmail.com:465`). Registration/login do not require SMTP. The legacy demo
seeder is disabled.

## Fresh setup

Install Docker Compose, host PostgreSQL, Python, flock, and cloudflared. Create
dedicated PostgreSQL roles/databases and restrict their access before deploying.
Clone these repositories as siblings, create the external `home-apps` network,
and configure the ignored backend `.env` from `.env.example`. Generate a random
JWT signing key of at least 32 bytes. Keep production secrets on the server.
Install a `~/bin/start-commercial-review` wrapper calling
`python3 /home/alex/commercial-review/commercial-review-be/scripts/start-commercial-review.py`.
No new database server or cloud account is needed on the existing home server.

Back up PostgreSQL with `pg_dump` and archive the uploads volume while API writes
are paused; retain both together. Restore into a separate database/volume first
and verify record/image counts before replacing any live data.
