---
description: One compose file for Portainer, Komodo, Dockge and others, and what each service needs if you set it up by hand.
---

# Any other tool

Most tools that run containers take a compose file. If yours doesn't, the tables [below](#what-each-service-needs) say
what to enter for each service. You need a linux/amd64 server with 8 GB of memory, and a domain that points to it.

## One file for Portainer, Komodo, Dockge and others

This file needs no other files beside it. In Portainer, paste it under **Stacks**, **Add stack**, **Web editor**. Then
set the six variables below as the stack's environment variables.

```yaml title="compose.yml"
services:
  crawlstone:
    image: ghcr.io/crawlstone/crawlstone:1.0.0-beta.4
    restart: unless-stopped
    stop_grace_period: 45s
    mem_limit: 4g
    # Passes on every variable you add. Portainer calls the file stack.env, other tools .env
    env_file:
      - path: .env
        required: false
      - path: stack.env
        required: false
    environment:
      SERVER_PUBLIC_URL: ${SERVER_PUBLIC_URL:?}
      SERVER_KILLED_AFTER_SECONDS: 45
      DATABASE_CONNECTION_STRING: Host=crawlstone-postgres;Database=crawlstone;Username=crawlstone;Password=${POSTGRES_PASSWORD:?}
      SEARXNG_BASE_URL: http://crawlstone-searxng:8080
      ENCRYPTION_KEY: ${ENCRYPTION_KEY:?}
      ADMIN_PASSWORD: ${ADMIN_PASSWORD:?}
      FETCH_REFUSED_ADDRESSES_0: ${FETCH_REFUSED_ADDRESSES_0:?}
    ports:
      - "127.0.0.1:8080:8080"

  crawlstone-postgres:
    image: postgres:18
    restart: unless-stopped
    environment:
      POSTGRES_DB: crawlstone
      POSTGRES_USER: crawlstone
      POSTGRES_PASSWORD: ${POSTGRES_PASSWORD:?}
    volumes:
      - postgres-data:/var/lib/postgresql

  crawlstone-searxng:
    image: searxng/searxng:2026.12.20-7338ddb46
    restart: unless-stopped
    environment:
      SEARXNG_SECRET: ${SEARXNG_SECRET:?}
      GRANIAN_HOST: 0.0.0.0
    configs:
      - source: searxng
        target: /etc/searxng/settings.yml

configs:
  searxng:
    content: |
      use_default_settings: true
      search:
        formats: [html, json]
      engines:
        - name: bing
          disabled: false
        - name: bing news
          disabled: false
        - name: bing images
          disabled: false
        - name: mwmbl
          disabled: false
      outgoing:
        request_timeout: 6.0

volumes:
  postgres-data:
```

| Variable | Value |
|---|---|
| `SERVER_PUBLIC_URL` | Your domain, such as `https://crawlstone.example.com` |
| `FETCH_REFUSED_ADDRESSES_0` | The server's public IP address, so that nobody scrapes what else runs on the server |
| `ADMIN_PASSWORD` | What you sign in with as `admin`, 12 characters or more |
| `ENCRYPTION_KEY` | From `openssl rand -hex 32`. Keep a copy outside the server |
| `POSTGRES_PASSWORD` | From `openssl rand -hex 32` |
| `SEARXNG_SECRET` | From `openssl rand -hex 32` |

Crawlstone now answers on port **8080** of the server itself. [Connect your reverse proxy](reverse-proxy.md) to it, open
your domain, and go on with the [first steps](first-steps.md).

Chrome runs without its [sandbox](../operations.md#chromes-sandbox) here, so `/health/ready` says `Degraded` once Chrome
has started. Crawlstone works the same, and you can
[turn the sandbox on](../operations.md#turn-it-on-for-the-whole-server) for the whole server.

For a new version, back up the database, change the version of the image and deploy again.

## What each service needs

All three have to share one Docker network. Only Crawlstone gets a domain.

| Service | Image | Port | Storage |
|---|---|---|---|
| [**Crawlstone**](#crawlstone) | `ghcr.io/crawlstone/crawlstone` | **8080** | none |
| [**Postgres**](#postgres) | `postgres:18` | 5432 | a volume, back it up |
| [**SearXNG**](#searxng) | `searxng/searxng` | 8080 | none |

### Crawlstone

The API, the dashboard, the jobs and a Chrome of its own. It speaks plain http on port **8080**, and your proxy adds
https. Docker Hub has the same image as `crawlstone/crawlstone`.

| Variable | Value |
|---|---|
| `DATABASE_CONNECTION_STRING` | `Host=<host>;Database=crawlstone;Username=crawlstone;Password=<password>` |
| `ENCRYPTION_KEY` | A random text of 32 characters or more. It encrypts every secret you enter in the dashboard |
| `ADMIN_PASSWORD` | Creates the account `admin` at the first start, 12 characters or more. Later changes do nothing |
| `SERVER_PUBLIC_URL` | The address people open, with `https://` |
| `SEARXNG_BASE_URL` | `http://<host>:8080` |
| `FETCH_REFUSED_ADDRESSES_0` | The server's public IP address, which Crawlstone then never scrapes. `_1` takes a second one |

- **Health check:** `/health/ready`, which the image already uses for its own.
- **Memory:** 4 GB or more, see [Memory](../operations.md#memory).
- **Stop time:** 45 seconds, or running pages are cut off. Set `SERVER_KILLED_AFTER_SECONDS` to the same number.
- **Chrome's sandbox** needs a [seccomp profile](../operations.md#chromes-sandbox). Without it everything works, with one
  protection less.
- **One container only.** Its limits count within one process, so a second one would double them. A
  short overlap during a deployment does no harm.

Everything else is optional and listed under [Configuration](../configuration.md).

### Postgres

Any Postgres 18 will do, also one you already run. Crawlstone needs an empty database and a user that owns it, and
creates its tables itself.

| Variable | Value |
|---|---|
| `POSTGRES_DB` | `crawlstone` |
| `POSTGRES_USER` | `crawlstone` |
| `POSTGRES_PASSWORD` | Letters and digits alone. It counts only when the storage is new |

- **Storage:** a volume at `/var/lib/postgresql`.
- **Connect directly**, not through a pooler in transaction mode.
- **For a server that asks for TLS**, add `;SSL Mode=Require` to the connection string.

### SearXNG

It searches the web. You can leave it out if you have a key for Brave or Serper. Then set `SEARXNG_BASE_URL` to nothing.

| Variable | Value |
|---|---|
| `SEARXNG_SECRET` | Any long random text |
| `GRANIAN_HOST` | `0.0.0.0`, or it may not answer the other containers |

It also needs the file [settings.yml](https://github.com/crawlstone/crawlstone/blob/main/deploy/searxng/settings.yml) at
`/etc/searxng/settings.yml`. Without it, SearXNG refuses to answer in JSON and every search fails.
