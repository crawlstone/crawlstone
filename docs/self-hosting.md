---
description: Run Crawlstone on your own server with Docker Compose, from an empty folder to the first scraped page.
---

# Self-hosting

Crawlstone runs on your server with Docker Compose, in three containers: Crawlstone with its own Chrome, Postgres for
everything it stores, and SearXNG for web searches. You need a linux/amd64 server with 8 GB of memory, Docker, and a
domain that points to the server.

To look around on your own machine first, start with [Development](development.md). It takes two commands and no
domain.

## Install it

Run this on the server, in the folder that shall hold the folder `crawlstone`, with your own domain at the end:

```bash
curl -fsSL https://github.com/crawlstone/crawlstone/releases/download/v1.0.0-beta.1/install.sh | sh -s -- crawlstone.example.com
```

It starts the containers with passwords and a certificate of their own, and Caddy, which needs the ports 80 and 443 and
gets the https certificate. At the end it prints the admin's login.

The image comes from `ghcr.io/crawlstone/crawlstone`. Docker Hub has the same one as `crawlstone/crawlstone`.

If you already have a reverse proxy, put `--no-proxy` before the domain and [connect yours](#4-put-it-behind-https).

> [!WARNING]
> Keep a copy of `crawlstone/.env` somewhere safe, apart from your database backups. The certificate in it encrypts
> sessions and every secret you enter in the dashboard, and nobody can read those without it.

Sign in at `https://<domain>`, change the password under **Account**, and [scrape a page](#scrape-a-page). All other
settings have defaults, listed under [Configuration](configuration.md).

## Build it from the source instead

The next five steps do by hand what the installer does, with an image your server builds.

### 1. Get the code

```bash
git clone https://github.com/crawlstone/crawlstone.git
cd crawlstone/deploy
```

Stay in the folder `deploy` for all further commands. Its `compose.yml` is the one for a server. The one in the folder
above is for development, and its passwords are public.

### 2. Create the secrets

This makes the passwords and a certificate, and writes them to `.env`. Put your own domain into `SERVER_PUBLIC_URL`
before you run it.

```bash
umask 077
password=$(openssl rand -hex 32)
openssl req -x509 -newkey rsa:3072 -noenc -days 3650 -subj "/CN=crawlstone-data-protection" -keyout key.pem -out cert.pem
openssl pkcs12 -export -inkey key.pem -in cert.pem -out crawlstone.p12 -passout stdin <<< "$password"
shred -u key.pem cert.pem

cat > .env <<EOF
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

All other settings have defaults, listed under [Configuration](configuration.md).

### 3. Start it

```bash
docker compose up -d --build --wait
curl http://127.0.0.1:8080/health/ready
```

The first build takes a few minutes. The second command answers `Healthy`. If Crawlstone doesn't start, its
log names the setting that is wrong or missing:

```bash
docker compose logs crawlstone | grep -e 'Hosting failed to start' -e 'Unhandled exception'
```

### 4. Put it behind https

Signing in only works over https. If the ports 80 and 443 are free, let Caddy do it, which also gets the certificate:

```bash
cat >> .env <<EOF
COMPOSE_PROFILES=caddy
CRAWLSTONE_DOMAIN=crawlstone.example.com
EOF
docker compose up -d --wait
```

If you already have a reverse proxy, forward your domain to `127.0.0.1:8080` instead. The proxy has to send
`X-Forwarded-For` and `X-Forwarded-Proto` and let WebSockets through. One that runs in a container needs the network
`crawlstone-server_default` and the address `crawlstone:8080`.

If the sign-in fails, Crawlstone doesn't trust the address your proxy connects from. Add its network to `.env` as
`SERVER_TRUSTED_NETWORKS_1`, since `compose.yml` already uses number 0 for its own network, `172.30.80.0/24`. If your
server uses that range for something else, change it in both places of `compose.yml`.

### 5. Create the admin

> [!WARNING]
> The first visitor creates the admin account, so open your domain as soon as it answers.

Open `https://<domain>`, choose a username and a password, and select **Create account**.

## Scrape a page

1. Go to **API keys**, select **Issue key** and copy the key. You see it only once.
2. Scrape a page with it:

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

1. Create a service of type **Docker Compose** from the repository, with `deploy/compose.yml` as the compose path.
2. Switch on **Isolated Deployments**. Without it, Crawlstone could reach another project's `postgres`.
3. Enter the lines of your `.env` as the environment, without `COMPOSE_PROFILES`.
4. Add your domain for the service `crawlstone`, port `8080`, with https, and deploy.
5. Traefik reaches Crawlstone from a network of its own. Find its range with `docker network inspect`, set it as
   `SERVER_TRUSTED_NETWORKS_1`, and deploy again. Until then the sign-in fails.

## Related

- [Configuration](configuration.md): every setting with its default.
- [Operations](operations.md): upgrades, backups and what to do when something breaks.
- [The dashboard](dashboard/index.md): what you can do once it runs.
