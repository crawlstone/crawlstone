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

Crawlstone answers on port **8080** with plain http, and a reverse proxy in front of it adds https.

To look around on your own machine first, start with [Development](development.md). It takes two commands and no
domain.

## Quick install

Run this on the server, in the folder that shall hold the folder `crawlstone`, with your own domain at the end:

```bash
curl -fsSL https://github.com/crawlstone/crawlstone/releases/download/v1.0.0-beta.4/install.sh |
  sh -s -- crawlstone.example.com
```

It creates the passwords, starts the containers together with Caddy, which gets the https certificate, and prints the
admin's login. The ports 80 and 443 have to be free. If you already have a reverse proxy, put `--no-proxy` before the
domain and [connect yours](install/reverse-proxy.md). The installer asks `api.ipify.org` and `api6.ipify.org` for the
server's public addresses, which Crawlstone then doesn't fetch.

> [!WARNING]
> Keep a copy of `crawlstone/.env` somewhere safe, apart from your database backups. The `ENCRYPTION_KEY` in it encrypts
> every secret you enter in the dashboard, and nobody can read those without it.

Then open `https://<domain>`, sign in, and go on with the [first steps](install/first-steps.md).

## Set it up with your own tools

| Guide | Take it when |
|---|---|
| [Dokploy](install/dokploy.mdx) | Dokploy runs your server. Take the template, or add each service on its own |
| [Coolify](install/coolify.md) | Coolify runs your server |
| [Docker Compose](install/compose.md) | You want what the installer does, step by step, or build the image from the source |
| [Any other tool](install/services.md) | You use Portainer, Komodo, Dockge or something else. It has one file for all, and what each service needs |
| [Reverse proxy](install/reverse-proxy.md) | nginx, Traefik or Caddy already answers on your server |
