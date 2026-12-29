<p align="center">
  <picture>
    <source media="(prefers-reduced-motion: reduce) and (prefers-color-scheme: dark)" srcset="docs/public/logo-on-dark.svg">
    <source media="(prefers-reduced-motion: reduce)" srcset="docs/public/logo-on-light.svg">
    <source media="(prefers-color-scheme: dark)" srcset="docs/public/greeting-on-dark.gif">
    <img src="docs/public/greeting-on-light.gif" alt="Crawlstone" width="352">
  </picture>
</p>

<p>
  <picture>
    <source media="(prefers-reduced-motion: reduce)" srcset="docs/public/readme-overview.png">
    <img src="docs/public/readme-overview.gif" alt="The web, as clean markdown. Crawlstone is the open-source, self-hosted Firecrawl alternative: it scrapes a page, PDF or Word file, searches the web, crawls a whole site or maps its addresses, through its own API or one compatible with Firecrawl's /v2. Why Crawlstone: it runs beside Postgres and SearXNG, has screenshots and page actions, a key for each app with its own limit, and the Apache-2.0 license. Firecrawl, self-hosted, by its own guide of December 2026, runs beside Postgres, Redis, RabbitMQ and Playwright. Its screenshots and page actions need Fire-engine, which isn't included, its API is open without keys, and its license is AGPL-3.0." width="100%">
  </picture>
</p>

## The dashboard

Activity shows the requests, running jobs and failures of the last 24 hours:

<p>
  <picture>
    <source media="(prefers-reduced-motion: reduce)" srcset="docs/public/readme-ember.png">
    <img src="docs/public/readme-ember.gif" alt="" width="100%" align="top">
  </picture>
  <img src="docs/public/activity-dark.png" alt="Activity with a chart of requests, two running jobs and the latest failures" width="100%" align="top">
</p>

[The dashboard](docs/dashboard/index.md) describes the other pages.

## Run it

On a linux/amd64 server with Docker and 8 GB of memory, with a domain that points to it:

```bash
curl -fsSL https://github.com/crawlstone/crawlstone/releases/download/v1.0.0-beta.5/install.sh | sh -s -- crawlstone.example.com
```

It gets the https certificate and prints the admin's login. [Self-hosting](docs/self-hosting.md) has the details.

To run it on your own machine, you need the .NET 11 SDK of `global.json` and Docker.

```bash
docker compose up -d --wait            # Postgres and SearXNG, on 127.0.0.1
export CHROME_PATH=/path/to/chrome     # without it Crawlstone fetches over HTTP alone
dotnet run --project src/Crawlstone    # http://localhost:5080, signed in as a made-up administrator
```

Issue a key on the API keys page, then:

```bash
curl http://localhost:5080/api/v1/scrape \
  -H "Authorization: Bearer $CRAWLSTONE_KEY" -H "Content-Type: application/json" \
  -d '{"url": "https://example.com"}'
```

You get the page as markdown, with its metadata and how it was fetched (shortened here):

```json
{
  "finalUrl": "https://example.com/",
  "statusCode": 200,
  "markdown": "This domain is for use in documentation examples without needing permission. …",
  "metadata": { "title": "Example Domain", "language": "en" },
  "fetch": { "rung": "http", "cache": "miss", "durationMs": 271 }
}
```

## Documentation

| Page | What's in it |
|---|---|
| [Self-hosting](docs/self-hosting.md) | Every way to set it up: the installer, Docker Compose, Dokploy, Coolify and other tools |
| [Configuration](docs/configuration.md) | Every setting and its default |
| [The dashboard](docs/dashboard/index.md) | What each page is for |
| [API](docs/api.md) | Endpoints, options and webhooks |
| [Switch from Firecrawl](docs/migrate-from-firecrawl.md) | Two settings, and what behaves differently |
| [Operations](docs/operations.md) | Upgrades, backups and troubleshooting |
| [Development](docs/development.md) | Building, running and testing it locally |
| [Architecture](docs/architecture.md) | How it works, and why it is built that way |
| [UI rules](docs/ui-rules.md) | How the dashboard looks and behaves |
| [Backlog](docs/backlog.md) | Known limits, open decisions and what isn't built |

Coding agents start at [CLAUDE.md](.claude/CLAUDE.md).

## License

[Apache-2.0](LICENSE). The [third-party notices](docs/third-party-notices.md) name the works of others in it.
