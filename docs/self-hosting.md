---
description: Run Crawlstone on your own server with Docker Compose, from an empty folder to the first scraped page.
---

# Self-hosting

Crawlstone runs on your server with Docker Compose, in three containers: Crawlstone with its own Chrome, Postgres for
everything it stores, and SearXNG for web searches. You need a linux/amd64 server with 8 GB of memory, Docker, and a
domain that points to the server.

To look around on your own machine first, start with [Development](development.md). It takes two commands and no
domain.

## 1. Get the code

There is no published image yet, so your server builds it from the source:

```bash
git clone https://github.com/crawlstone/crawlstone.git
cd crawlstone
```

## 2. Add the compose file

Save this as `server.yml` in that folder. The `compose.yml` beside it is for development, and its passwords are public.

```yaml
name: crawlstone

services:
  crawlstone:
    build:
      context: .
      dockerfile: deploy/Dockerfile
    restart: unless-stopped
    # Chrome needs these three: a process that cleans up after it, more shared memory, and its sandbox
    init: true
    shm_size: 1gb
    security_opt:
      - seccomp=./deploy/chrome/seccomp.json
    mem_limit: ${CRAWLSTONE_MEMORY:-4g}
    stop_grace_period: ${CRAWLSTONE_STOP_SECONDS:-45}s
    env_file: .env
    environment:
      DATABASE_CONNECTION_STRING: "Host=postgres;Database=crawlstone;Username=crawlstone;Password=${POSTGRES_PASSWORD:?};Command Timeout=${CRAWLSTONE_COMMAND_TIMEOUT:-30}"
      SERVER_KILLED_AFTER_SECONDS: ${CRAWLSTONE_STOP_SECONDS:-45}
      SERVER_TRUSTED_NETWORKS_0: 172.30.80.0/24
    ports:
      - "127.0.0.1:${CRAWLSTONE_PORT:-8080}:8080"
    depends_on:
      postgres:
        condition: service_healthy
    logging:
      driver: local

  postgres:
    image: postgres:18
    restart: unless-stopped
    environment:
      POSTGRES_DB: crawlstone
      POSTGRES_USER: crawlstone
      POSTGRES_PASSWORD: ${POSTGRES_PASSWORD:?}
    volumes:
      - postgres-data:/var/lib/postgresql
    healthcheck:
      test: ["CMD", "pg_isready", "-h", "127.0.0.1", "-U", "crawlstone"]
      interval: 2s
      retries: 30
    logging:
      driver: local

  searxng:
    image: searxng/searxng:2026.12.20-7338ddb46
    restart: unless-stopped
    environment:
      SEARXNG_SECRET: ${SEARXNG_SECRET:?}
      GRANIAN_HOST: 0.0.0.0
    volumes:
      - ./deploy/searxng/settings.yml:/etc/searxng/settings.yml:ro
    logging:
      driver: local

networks:
  default:
    ipam:
      config:
        - subnet: 172.30.80.0/24

volumes:
  postgres-data:
```

If your server already uses the network `172.30.80.0/24`, pick another one and change it in both places.

## 3. Create the secrets

This makes the passwords and a certificate, and writes them to `.env`. Put your own domain into `SERVER_PUBLIC_URL`
before you run it.

```bash
umask 077
password=$(openssl rand -hex 32)
openssl req -x509 -newkey rsa:3072 -noenc -days 3650 -subj "/CN=crawlstone-data-protection" -keyout key.pem -out cert.pem
openssl pkcs12 -export -inkey key.pem -in cert.pem -out crawlstone.p12 -passout "pass:$password"
shred -u key.pem cert.pem

cat > .env <<EOF
COMPOSE_FILE=server.yml
SERVER_PUBLIC_URL=https://crawlstone.example.com
POSTGRES_PASSWORD=$(openssl rand -hex 32)
SEARXNG_SECRET=$(openssl rand -hex 32)
ENCRYPTION_CERTIFICATE=$(base64 -w0 crawlstone.p12)
ENCRYPTION_CERTIFICATE_PASSWORD=$password
EOF
```

> [!WARNING]
> Keep a copy of `.env` somewhere safe, apart from your database backups. The certificate in it encrypts sessions and
> every secret you enter in the dashboard, and nobody can read those without it.

`COMPOSE_FILE` lets you leave out `-f server.yml` in every command from here on. All other settings have defaults,
listed under [Configuration](configuration.md).

## 4. Start it

```bash
docker compose up -d --build --wait
curl http://127.0.0.1:8080/health/ready
```

The first build takes a few minutes. The second command answers `Healthy`. If Crawlstone doesn't start, its log names the setting that is
wrong or missing:

```bash
docker compose logs crawlstone | grep -e 'Hosting failed to start' -e 'Unhandled exception'
```

## 5. Put it behind https

Signing in only works over https, so you need a reverse proxy that forwards your domain to `127.0.0.1:8080`. It has to
send `X-Forwarded-For` and `X-Forwarded-Proto` and let WebSockets through. Caddy does all of that by itself and gets
the certificate too. This is the whole `Caddyfile`:

```text
crawlstone.example.com {
    reverse_proxy 127.0.0.1:8080
}
```

If your proxy runs in a container, connect it to the network `crawlstone_default` and forward to `crawlstone:8080`.
If the sign-in fails, Crawlstone doesn't trust the address your proxy connects from. Add its network to `.env` as
`SERVER_TRUSTED_NETWORKS_1`, since `server.yml` already uses number 0.

## 6. Create the admin and scrape a page

> [!WARNING]
> The first visitor creates the admin account, so open your domain as soon as it answers.

1. Open `https://<domain>`, choose a username and a password, and select **Create account**.
2. Go to **API keys**, select **Issue key** and copy the key. You see it only once.
3. Scrape a page with it:

```bash
curl https://<domain>/api/v1/scrape \
  -H "Authorization: Bearer <key>" -H "Content-Type: application/json" \
  -d '{"url": "https://example.com"}'
```

## Next steps

- [Back up](operations.md#backup-and-restore) the database every day.
- Turn on [two-factor sign-in](dashboard/sign-in.md#two-factor-sign-in), or let your team sign in through
  [your own provider](dashboard/sign-in.md#connect-a-provider).
- Check Chrome's sandbox. Take a screenshot in the [Playground](dashboard/playground.md), so that Chrome starts, and
  ask `/health/ready` again. `Healthy` means the sandbox works: set `BROWSER_SANDBOX=on`, so that no server update can
  quietly take it away. `Degraded` means Chrome runs [without it](operations.md#chromes-sandbox).
- If your server is behind a NAT, set `FETCH_REFUSED_ADDRESSES_0` to its public address. Otherwise anyone with a key can
  fetch pages from services that trust that address.
- Connect a [language model](dashboard/settings.md#language-model) if you want summaries and JSON, and add
  [proxies](dashboard/proxies.md) if sites refuse you.

## With Dokploy

These steps haven't been tried on a real Dokploy yet.

1. Commit `server.yml` to a fork, and create a service of type **Docker Compose** from it, with `server.yml` as the
   compose path.
2. Switch on **Isolated Deployments**. Without it, Crawlstone could reach another project's `postgres`.
3. Enter the lines of your `.env` as the environment, without `COMPOSE_FILE`.
4. Add your domain for the service `crawlstone`, port `8080`, with https, and deploy.
5. Traefik reaches Crawlstone from a network of its own. Find its range with `docker network inspect`, set it as
   `SERVER_TRUSTED_NETWORKS_1`, and deploy again. Until then the sign-in fails.

## Related

- [Configuration](configuration.md): every setting with its default.
- [Operations](operations.md): upgrades, backups and what to do when something breaks.
- [The dashboard](dashboard/index.md): what you can do once it runs.
