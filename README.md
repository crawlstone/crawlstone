<p align="center">
  <picture>
    <source media="(prefers-reduced-motion: reduce) and (prefers-color-scheme: dark)" srcset="docs/brand/logo-on-dark.svg">
    <source media="(prefers-reduced-motion: reduce)" srcset="docs/brand/logo-on-light.svg">
    <source media="(prefers-color-scheme: dark)" srcset="docs/brand/greeting-on-dark.gif">
    <img src="docs/brand/greeting-on-light.gif" alt="Crawlstone" width="352">
  </picture>
</p>

# Crawlstone

Crawlstone turns web pages into content a language model can read, and it searches the web. It is a
self-hosted replacement for Firecrawl: one ASP.NET Core application on .NET 11 with Postgres, Chrome and SearXNG
beside it.

It can:

- **scrape** a page to markdown, HTML, links, images, a screenshot, a summary or JSON of a shape you name, PDF and
  Word files included, and click, type and scroll before it reads
- **search** the web, and scrape what it finds
- **crawl** a site, **map** its addresses, and scrape a **batch** of them, as jobs with webhooks
- answer the `firecrawl-sdk` for .NET, so an application changes the address and the key alone
- show and change all of it in a dashboard, behind a sign-in with Authentik

## Run it

You need the .NET 11 SDK of `global.json` and Docker.

```bash
scripts/dev-services.sh                # Postgres and SearXNG, on 127.0.0.1
export CHROME_PATH=/path/to/chrome     # without it Crawlstone fetches over HTTP alone
export Crawlstone__Search__SearXng__BaseUrl=http://127.0.0.1:8888
dotnet run --project src/Crawlstone    # http://localhost:5080, signed in as a made-up administrator
```

Make a key on the page API keys, then:

```bash
curl http://localhost:5080/api/v1/scrape \
  -H "Authorization: Bearer $CRAWLSTONE_KEY" -H "Content-Type: application/json" \
  -d '{"url": "https://example.com"}'
```

The tests bring their own Postgres and need Docker and `CHROME_PATH`: `dotnet test --solution Crawlstone.slnx`.

## Read on

| You want to | Read |
|---|---|
| take Crawlstone over: what it can do, the way to production, what is yours to decide | [docs/plan/HANDOVER.md](docs/plan/HANDOVER.md) |
| run it on a server | [docs/operations.md](docs/operations.md) |
| know every setting | [.env.example](.env.example), or the page Settings |
| work on the code | [CLAUDE.md](CLAUDE.md), then [docs/bootstrap.md](docs/bootstrap.md) |
| know what was asked for, and how it was planned | [docs/request.md](docs/request.md), [docs/plan/](docs/plan/00-cto-plan.md) |
| know how the pages should look | [docs/ui-rules.md](docs/ui-rules.md) |

The native API describes itself at `/openapi/v1.json`, for callers with a key.

## Third-party notices

Crawlstone contains or changes these works of others:

| What | License | Where |
|---|---|---|
| Public Suffix List, publicsuffix.org, unchanged | MPL 2.0 | `src/Crawlstone.Engine/Infrastructure/Urls/Suffixes/public_suffix_list.dat`, which is its source |
| Lucide icons, some of them from Feather | ISC, MIT | `src/Crawlstone.Ui/wwwroot/licenses/lucide-ISC.txt` |
| Space Grotesk | OFL 1.1 | `src/Crawlstone.Ui/wwwroot/fonts/OFL-space-grotesk.txt` |
| JetBrains Mono | OFL 1.1 | `src/Crawlstone.Ui/wwwroot/fonts/OFL-jetbrains-mono.txt` |
| Docker's seccomp profile from moby/profiles, with two rules added | Apache 2.0 | `deploy/chrome/seccomp.json` |

The NuGet packages it runs with, those they bring along included:

- **MIT:** AngleSharp, Marten, Weasel, JasperFx, Wolverine, DocumentFormat.OpenXml, ReverseMarkdown, Tabula,
  OpenAI, Cronos, Humanizer, FastExpressionCompiler, Spectre.Console, Asp.Versioning, and those of Microsoft, Playwright for .NET among them
- **Apache 2.0:** PdfPig, OpenTelemetry, NewId, System.Linq.Dynamic.Core
- **BSD 2-Clause:** Markdig. **BSD 3-Clause:** Polly, NetTopologySuite
- **PostgreSQL License:** Npgsql

Playwright brings Node.js along (MIT, with the notices of its parts in `.playwright/` of the published app). The tests
use FluentAssertions 7, which must stay on 7: from 8 on it is no longer free.

The image also holds .NET's and Ubuntu's own packages and Chrome for Testing, under Google's terms. Postgres and
SearXNG (AGPL 3.0, unchanged) run as containers of their own. Whoever gives the image to others has to pass on
the license texts of all of these with it.

Crawlstone has none of Firecrawl's code. Its behavior was learned from Firecrawl's public documentation.
