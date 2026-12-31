---
description: Set up Crawlstone with Docker Compose by hand, from the published image or from the source.
---

# Docker Compose

These steps do by hand what the [installer](../self-hosting.md#quick-install) does. You need a linux/amd64 server with
8 GB of memory, Docker with its compose plugin, and a domain that points to the server.

## 1. Get the files

```bash
mkdir -p crawlstone/chrome crawlstone/searxng && cd crawlstone
version=1.0.0-beta.6
source=https://raw.githubusercontent.com/crawlstone/crawlstone/v$version/deploy

curl -fsSL "$source/compose.yml" -o compose.yml
curl -fsSL "$source/chrome/seccomp.json" -o chrome/seccomp.json
curl -fsSL "$source/searxng/settings.yml" -o searxng/settings.yml
```

`compose.yml` describes the containers, `seccomp.json` lets Chrome use its [sandbox](../operations.md#chromes-sandbox),
and `settings.yml` sets SearXNG up for Crawlstone.

## 2. Create the secrets

This makes the passwords and writes them to `.env`. Put your own domain and the server's public address into the first
two lines.

```bash
domain=crawlstone.example.com
address=203.0.113.7
umask 077

cat > .env <<EOF
CRAWLSTONE_VERSION=$version
CRAWLSTONE_DOMAIN=$domain
SERVER_PUBLIC_URL=https://$domain
FETCH_REFUSED_ADDRESSES_0=$address
ADMIN_PASSWORD=$(openssl rand -hex 12)
ENCRYPTION_KEY=$(openssl rand -hex 32)
POSTGRES_PASSWORD=$(openssl rand -hex 32)
SEARXNG_SECRET=$(openssl rand -hex 32)
EOF
grep ADMIN_PASSWORD .env
```

The last line prints the password you sign in with, as `admin`.

> [!WARNING]
> Keep a copy of `.env` somewhere safe, apart from your database backups. `ENCRYPTION_KEY` encrypts every secret you
> enter in the dashboard, and nobody can read those without it.

If the server has an IPv6 address too, add it as `FETCH_REFUSED_ADDRESSES_1`. All other settings have defaults, listed
under [Configuration](../configuration.md).

## 3. Start it

```bash
docker compose up -d --no-build --wait
curl http://127.0.0.1:8080/health/ready
```

The second command answers `Healthy`. If Crawlstone doesn't start, its log names the setting that is wrong or missing:

```bash
docker compose logs crawlstone | grep -e 'Hosting failed to start' -e 'Unhandled exception'
```

## 4. Put it behind https

You can only sign in over https. If the ports 80 and 443 are free, let Caddy do it, which also gets the certificate:

```bash
echo COMPOSE_PROFILES=caddy >> .env
docker compose up -d --no-build --wait
```

If you already have a reverse proxy, [connect that one](reverse-proxy.md) instead.

Open `https://<domain>`, sign in as `admin`, and go on with the [first steps](first-steps.md).

## Build the image from the source

Take a checkout instead of the files of step 1, and work in its folder `deploy`. The `compose.yml` in the folder above
is for development, and its passwords are public.

```bash
git clone https://github.com/crawlstone/crawlstone.git
cd crawlstone/deploy
```

Do step 2 without the line `CRAWLSTONE_VERSION`. In the steps 3 and 4 write `--build` instead of `--no-build`. The first
build takes a few minutes.
