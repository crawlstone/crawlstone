---
description: Set up Crawlstone with Postgres and SearXNG in Coolify from one compose file.
---

# Coolify

Coolify takes everything as one service from a compose file, and makes the passwords and the domain itself. You need
Coolify on a linux/amd64 server with 8 GB of memory for Crawlstone alone. These steps were tried with Coolify 4.7.

1. In your project, add a resource of the kind **Docker Compose**, paste this and save:

   ```yaml
   services:
     crawlstone:
       image: ghcr.io/crawlstone/crawlstone:1.0.0-beta.4
       stop_grace_period: 45s
       mem_limit: 4g
       environment:
         - SERVICE_URL_CRAWLSTONE_8080
         - SERVER_PUBLIC_URL=$SERVICE_URL_CRAWLSTONE
         - SERVER_KILLED_AFTER_SECONDS=45
         - DATABASE_CONNECTION_STRING=Host=crawlstone-postgres;Database=crawlstone;Username=crawlstone;Password=$SERVICE_PASSWORD_POSTGRES
         - SEARXNG_BASE_URL=http://crawlstone-searxng:8080
         - ENCRYPTION_KEY=$SERVICE_PASSWORD_64_ENCRYPTION
         - ADMIN_PASSWORD=$SERVICE_PASSWORD_ADMIN
         - FETCH_REFUSED_ADDRESSES_0=${SERVER_ADDRESS:?}

     crawlstone-postgres:
       image: postgres:18
       environment:
         - POSTGRES_DB=crawlstone
         - POSTGRES_USER=crawlstone
         - POSTGRES_PASSWORD=$SERVICE_PASSWORD_POSTGRES
       volumes:
         - postgres-data:/var/lib/postgresql

     crawlstone-searxng:
       image: searxng/searxng:2026.12.20-7338ddb46
       environment:
         - SEARXNG_SECRET=$SERVICE_PASSWORD_64_SEARXNG
         - GRANIAN_HOST=0.0.0.0
       volumes:
         - type: bind
           source: ./settings.yml
           target: /etc/searxng/settings.yml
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
   ```

2. Under **Domains**, set your domain for the service `crawlstone`, with `https://`. The port behind it stays **8080**, where
   Crawlstone listens.
3. Under **Environment Variables**, set `SERVER_ADDRESS` to the server's public IP address. Crawlstone then never scrapes
   it, so nobody gets at what else runs on the server.
4. Under **General**, note the **Admin password**, which you sign in with. Under **Environment Variables**, copy
   `SERVICE_PASSWORD_64_ENCRYPTION` to a place outside this server: nobody can read the stored secrets without it.
5. Select **Deploy**.

Open your domain, sign in as `admin`, and go on with the [first steps](first-steps.md).

> [!NOTE]
> Chrome runs without its [sandbox](../operations.md#chromes-sandbox) here, so `/health/ready` says `Degraded` once
> Chrome has started. Crawlstone works the same, and you can
> [turn the sandbox on](../operations.md#turn-it-on-for-the-whole-server) for the whole server.

For a new version, back up the database, change the version of the image and deploy again.
