# Commercial Review on the home server

The backend now lives at the repository root. It uses ASP.NET Core 8, PostgreSQL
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
- Persistent ASP.NET protection keys: `commercial-review_data_protection`.
- Tunnel: `commercial-review-tunnel.service`.

Never commit `.env`, private database settings, uploaded user files or dumps.
Do not use `docker compose down -v`: it deletes uploaded files and protection keys.
Production database access is limited to the Docker subnet; development access
is allowed from LAN/localhost. Development credentials remain on the server.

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
`EmailSettings__Password` and `EmailSettings__Ssl`. Registration/login do not
require SMTP. The legacy demo seeder is disabled.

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
