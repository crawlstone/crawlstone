---
description: What Crawlstone needs on a server, the quickest way to install it, and guides for setting it up your own way.
---

# Self-hosting

Crawlstone runs on your server in three containers:

| Container | What it does |
|---|---|
| **Crawlstone** | The API, the dashboard, the jobs and a Chrome of its own |
| **Postgres** | Stores everything: pages, jobs, keys and settings |
| **SearXNG** | Searches the web |

You need a linux/amd64 server with 8 GB of memory, Docker, and a domain that points to the server.

The quick install below sets up all three. You can also [set them up one by one](install/docker.md).

To look around on your own machine first, start with [Development](development.md). It takes two commands and no
domain.

## Quick install

Run this on the server, in the folder that shall hold the folder `crawlstone`, with your own domain at the end:

```bash
curl -fsSL https://github.com/crawlstone/crawlstone/releases/download/v1.0.0-beta.1/install.sh |
  sh -s -- crawlstone.example.com
```

It creates the passwords, starts the containers together with Caddy, which gets the https certificate, and prints the
admin's login. The ports 80 and 443 have to be free. If you already have a reverse proxy, put `--no-proxy` before the
domain and [connect yours](install/reverse-proxy.md). The installer asks `api.ipify.org` and `api6.ipify.org` for the
server's public addresses, which Crawlstone then doesn't fetch.

> [!WARNING]
> Keep a copy of `crawlstone/.env` somewhere safe, apart from your database backups. The certificate in it encrypts
> sessions and every secret you enter in the dashboard, and nobody can read those without it.

Then open `https://<domain>`, sign in, and go on with the [first steps](install/first-steps.md).

## Set it up your own way

| Guide | Take it when |
|---|---|
| [Docker Compose](install/compose.md) | You want the installer's setup, but do each step yourself or build the image from the source |
| [Container by container](install/docker.md) | You want to start and understand every container on its own, with plain `docker run` |
| [Dokploy](install/dokploy.md) | Dokploy manages your server, and Postgres, SearXNG and Crawlstone become services there |
| [Reverse proxy](install/reverse-proxy.md) | nginx, Traefik or Caddy already answers on your server |

All of them use the same image, `ghcr.io/crawlstone/crawlstone`. Docker Hub has it too, as `crawlstone/crawlstone`.
