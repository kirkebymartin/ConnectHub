# Self-hosting ConnectHub

Three containers on a single VPS, fronted by Caddy (automatic HTTPS from Let's Encrypt):

| Container | Image                                            | Role                                    |
|-----------|--------------------------------------------------|-----------------------------------------|
| `db`      | `mcr.microsoft.com/mssql/server:2022-latest`     | SQL Server Express                      |
| `api`     | built from [`Dockerfile.api`](Dockerfile.api)    | ASP.NET Core broker + admin API         |
| `web`     | built from [`Dockerfile.web`](Dockerfile.web)    | Caddy serving the SPA + reverse proxy   |

Both the SPA and the API are served from the same origin (`https://DOMAIN`) — the
API is exposed under `/api/*`, `/connect/*`, and `/auth/*`; everything else
falls through to the React app.

## Prerequisites

- A VPS (2 vCPU / 4 GB RAM is plenty — Hetzner CX22, DigitalOcean, Linode, etc.)
- Docker Engine + Compose v2 on the VPS
- A domain you control. Create an **A record** for e.g. `connecthub.example.com`
  pointing at the VPS's public IP.

## Deploy

```bash
# On the VPS
git clone <your repo> /opt/connecthub
cd /opt/connecthub/deploy
cp .env.example .env

# Fill in DOMAIN, LE_EMAIL, DB_PASSWORD, PASETO_KEY.
# Generate a fresh PASETO key with:
openssl rand -hex 32

nano .env   # edit values

docker compose up -d --build
docker compose logs -f web   # watch Caddy obtain the Let's Encrypt cert
```

First startup does three things:

1. SQL Server initialises its system databases (~30 s).
2. The API applies EF migrations, seeds the 98 Danish municipalities, default
   pricing plans, and the `admin@connecthub.local` / `ChangeMe!123` admin user.
3. Caddy requests a certificate for your domain on first HTTPS hit.

Hit `https://DOMAIN` — you should see the login screen.

## Updating

```bash
cd /opt/connecthub
git pull
cd deploy
docker compose up -d --build
```

Migrations apply on API startup.

## Backups

The only stateful volumes you need to snapshot / back up are:

- `connecthub_db_data`  — SQL Server data files
- `connecthub_api_keys` — Data Protection keys (encrypt PASETO secrets, SFTP
  creds; losing these makes all stored secrets unreadable)
- `connecthub_caddy_data` — TLS certs (Let's Encrypt will re-issue if lost,
  but you'll hit rate limits if you reset too often)

A simple cron job:

```bash
# Daily DB dump
docker exec connecthub-db-1 /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa \
  -P "$DB_PASSWORD" -C -Q "BACKUP DATABASE [ConnectHub] TO DISK = '/var/opt/mssql/backups/$(date +%F).bak'"
```

Snapshot the volumes via your VPS provider's disk-snapshot feature for a
belt-and-braces approach.

## Post-deploy checklist

- [ ] Change the seeded admin password: sign in as `admin@connecthub.local`,
      open the Users page, disable the account and create a fresh SystemAdmin
      for yourself. (Or reset its password via the UI.)
- [ ] Rotate `PASETO_KEY`? Only if it leaked — rotating invalidates every
      issued PASETO immediately and forces every integration to fetch a new
      token. Do it during a maintenance window.
- [ ] Point SPF/DMARC for your domain's mail if you wire SMTP into
      `SendInvoiceHandler` later.
- [ ] Add a CDN / HTTP cache in front if traffic grows — Caddy's `encode`
      already covers gzip/zstd for the SPA bundle, so it's fine without one
      at low scale.

## Troubleshooting

**Caddy fails to get a cert.** Check DNS is actually pointing at the VPS
(`dig +short $DOMAIN`) and that ports 80 and 443 are open on the VPS firewall.

**API returns 502 through Caddy.** `docker compose logs api` — usually the DB
isn't ready yet; compose's healthcheck retries for 3 minutes. If it runs out,
bump `start_period` in `docker-compose.yml`.

**I lost my Data Protection keys volume.** All existing `ApiClient` encrypted
secrets and stored SFTP creds are now unreadable. Rotate every API client's
secret and re-enter any SFTP passwords / private keys on the affected
connections. Nothing else is corrupted.

**Where do I see the admin UI?** Nowhere other than `https://DOMAIN`. There is
no separate port for the SPA; Caddy serves it from the root.

## Scaling up

If you outgrow one VPS, the cleanest splits are:

1. **Move SQL Server to a managed DB** (Azure SQL, AWS RDS). Update
   `ConnectionStrings__ConnectHub` and drop the `db` service from compose.
2. **Run the API behind a load balancer.** Make sure the Data Protection
   keys are shared (Azure Blob, Redis) — otherwise tokens issued by one node
   can't be decrypted by another.
3. **Put a CDN (Cloudflare) in front of Caddy.** Caddy already encodes gzip;
   the CDN just offloads bandwidth.
