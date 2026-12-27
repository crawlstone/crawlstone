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

## Why Crawlstone

You can host Firecrawl yourself too. This is what its default setup has beside ours, by
[its own guide](https://docs.firecrawl.dev/contributing/self-host) of December 2026:

| | Crawlstone | Firecrawl, self-hosted |
|---|---|---|
| Screenshots and page actions | included | need Fire-engine, which isn't included |
| Access to the API | a key for each app, with its own limit | open, without keys |
| Runs beside it | Postgres, SearXNG | Postgres, Redis, RabbitMQ, Playwright |
| License | Apache-2.0 | AGPL-3.0 |

Firecrawl Cloud does more, such as agents and interactive browser sessions. The [backlog](docs/backlog.md#not-built)
lists what Crawlstone doesn't have.

## The dashboard

Activity shows the requests, running jobs and failures of the last 24 hours:

<img src="docs/public/activity-dark.png" alt="Activity with a chart of requests, two running jobs and the latest failures" width="100%">

In the Playground you try a request before you write any code. Here it scraped a Wikipedia article to markdown, and
"Get code" gives you the same request for your app:

<img src="docs/public/playground-dark.png" alt="The Playground with a scraped Wikipedia article" width="100%">

[The dashboard](docs/dashboard/index.md) describes the other pages.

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

Coding agents start at [CLAUDE.md](.claude/CLAUDE.md).

## License

[Apache-2.0](LICENSE). The [third-party notices](docs/third-party-notices.md) name the works of others in it.
