<p align="center">
  <picture>
    <source media="(prefers-reduced-motion: reduce) and (prefers-color-scheme: dark)" srcset="docs/public/logo-on-dark.svg">
    <source media="(prefers-reduced-motion: reduce)" srcset="docs/public/logo-on-light.svg">
    <source media="(prefers-color-scheme: dark)" srcset="docs/public/greeting-on-dark.gif">
    <img src="docs/public/greeting-on-light.gif" alt="Crawlstone" width="352">
  </picture>
</p>

Crawlstone turns web pages into content a language model can read, and it searches the web. It is a
self-hosted replacement for Firecrawl: one ASP.NET Core application on .NET 11 with Postgres, Chrome and SearXNG
beside it.

- **Scrape** a page, PDF or Word file to markdown, HTML, links, a screenshot, a summary or JSON of your own shape.
  It can click, type and scroll first.
- **Search** the web, and scrape what it finds.
- **Crawl** a site, **map** its addresses, or scrape a **batch** of them, as jobs with webhooks.
- **Replace Firecrawl** in an app that uses the .NET `firecrawl-sdk`: change the address and the key.
- **Watch and configure** it in a dashboard, behind a local admin account, any OpenID Connect provider,
  or both. The local admin can turn on two-factor sign-in.

## Run it

This runs it on your machine. For a server, follow [Self-hosting](docs/self-hosting.md).

You need the .NET 11 SDK of `global.json` and Docker.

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

## Documentation

| Page | Read it when |
|---|---|
| [Self-hosting](docs/self-hosting.md) | you put it on your own server |
| [Configuration](docs/configuration.md) | you look for a setting |
| [The dashboard](docs/dashboard/index.md) | you want to know what each page is for |
| [API](docs/api.md) | you call Crawlstone, or switch an app over from Firecrawl |
| [Operations](docs/operations.md) | you upgrade, back up or troubleshoot it |
| [Development](docs/development.md) | you build, run and test it on your machine |
| [Architecture](docs/architecture.md) | you want to know how it works, and why it is built that way |
| [UI rules](docs/ui-rules.md) | you change anything people see |
| [Backlog](docs/backlog.md) | you look for known limits, open decisions and what isn't built |

Coding agents start at [CLAUDE.md](.claude/CLAUDE.md). Third-party licenses are in
[docs/third-party-notices.md](docs/third-party-notices.md).
