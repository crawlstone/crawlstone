# 50 Search

Web search behind one interface, with optional scraping of each hit. Provider facts: `research/engine.md` §6.

## 1. Contracts

```csharp
// Features/Searching
public interface ISearcher { Task<SearchResult> SearchAsync(SearchRequest request, Caller caller, CancellationToken cancellationToken); }

public interface ISearchProvider
{
    SearchProviderKind Kind { get; }                       // SearXng, Brave, Serper
    bool IsConfigured { get; }                             // reads IOptionsMonitor on each call
    IReadOnlySet<SearchSource> Sources { get; }            // Web, News, Images
    Task<ProviderResult> SearchAsync(ProviderQuery query, CancellationToken cancellationToken);
}
```

`ProviderQuery` is one source per call: `Text, Source, Count, Page, TimeRange, Country, Language, Location, SafeSearch`.
A provider maps it to its own parameters and reads its own response; nothing provider-specific leaves the adapter.
`SearchProviderException(Kind, Reason: RateLimited | Unauthorized | Unavailable | Timeout | BadResponse)` is its only
failure.

## 2. Results

| Source | Item |
|---|---|
| web | `position, url, title, description, category?`, `page?` (a `ScrapeResult`) |
| news | the same plus `date` (ISO when it parses, else the provider's text), `imageUrl` |
| images | `position, title, imageUrl, imageWidth, imageHeight, url` |

`position` counts from 1 per source after deduplication.

## 3. Pipeline

1. **Build the query.** `includeDomains` becomes `(site:a OR site:b)`, `excludeDomains` becomes `-site:x`. SearXNG
   passes both to its engines. The result is filtered by host again, since engines ignore operators at times.
2. **Pick the provider.** `Search:Order` (default `SearXng, Brave, Serper`), skipping those not configured, not able
   to serve the source, or in cool-down.
3. **Call** each source in parallel. Paging: ask for further pages until `limit` is reached, a page adds nothing new,
   or 5 pages were read.
4. **Fall back** to the next provider on an exception, or when the first returns no hit and reports failed engines. A
   provider that was rate limited or unauthorized rests for 5 minutes (`Search:CooldownSeconds`, in memory).
5. **Clean.** Normalize URLs (`40-jobs.md` §5), drop duplicates, strip HTML from titles and descriptions, decode
   entities, cut to `limit`.
6. **Scrape** when asked: hits of web and news in parallel (`Search:ScrapeConcurrency` 5) through `IScraper`, each
   with the smaller of its own timeout and the time left minus 500 ms. A failed scrape keeps the hit and adds a
   warning; the search never fails because of one.

No provider at all gives `search_unavailable`, naming the settings page. Every provider failed: `search_unavailable`
with the reasons. Zero hits without failures: 200 with empty lists.

## 4. Providers

| | SearXNG (default) | Brave | Serper |
|---|---|---|---|
| Configured by | `Search:SearXng:BaseUrl` | `Search:Brave:ApiKey` (secret) | `Search:Serper:ApiKey` (secret) |
| Sources | web, news, images by category | web, news, images endpoints | search, news, images endpoints |
| Time range | `time_range` day, week, month, year | `freshness` | `tbs` |
| Page size | the engine's, paged by `pageno` | `count` up to 20, `offset` | `num`, `page` |
| Language, country | `language` as `de-AT` | `search_lang`, `country` | `hl`, `gl` |
| `location` | ignored | ignored | passed on; refused with a 400, it is asked again without |
| Notes | 200 with no hit and a filled `unresponsive_engines` is a **failure**; engine names it does not know are silently replaced by the defaults | adapter tested on recorded shapes from its docs | the same |

Base addresses of Brave and Serper are constants with an override for tests. All three clients are named `HttpClient`s.
They are operator-configured services: `AddressGuard` does not apply, SearXNG sits on a private address.

## 5. SearXNG in compose

Own `settings.yml` under `deploy/searxng/` with JSON output on, the limiter off (private network only, no published
port), a secret key from the environment. Engines on top of the defaults: `bing`, `bing news`, `bing images`, `mwmbl`,
which answered from a cloud address on 2026-12-21; the search builder checks again and records the result with a date.
Request timeout 6 s. `80-ops.md` §2 has the service.

## 6. Compat mapping

- `sources` strings or objects; `limit` applies per source; `tbs` `qdr:h|d|w|m|y` and `cdr:1,cd_min,cd_max` map to
  `timeRange` (hour becomes day with a warning on SearXNG); `sbd:1` sorts by date where dates exist; `location` is
  passed on to Serper and otherwise only used for its country. A country gets the language
  most of its sites use, with a warning where it has several. The native API has no `location`.
- `categories`: `github` adds `site:github.com`; `pdf` adds `filetype:pdf`; `research` adds a fixed list of scholarly
  sites. Such hits carry `category`. Others give 400.
- `scrapeOptions` absent, or with empty `formats`: no scraping. With them, hits carry the document fields next to
  `url`, `title` and `description`.
- `data` is an object and holds a key only for requested sources, always as an array.

## 7. Edge cases

- `limit` 100 with scraping: only as many hits are scraped as the time allows; the rest carry no content and one warning
  tells how many.
- The query holds operators already (`site:`): passed through.
- The same hit from several engines: one item, best position.
- A SearXNG that answers 403 (JSON not enabled) or HTML: `BadResponse` with a sentence that names the setting.
- Descriptions may be null. Compat keeps the field out, the SDK accepts that.

## 8. Keyless alternatives

Tested on 2026-12-21 (`research/engine.md` §6): none is reliable enough as a provider of its own. Not built.

## 9. Tests

- Adapter tests against recorded JSON fixtures served by the test site, one per source and failure reason.
- `Searcher` with fake providers: order, fallback, cool-down on `FakeTimeProvider`, deduplication, paging, domain
  filters.
- Endpoint tests native and compat, with and without scraping against the test site.
- `Live` category: SearXNG container, one query per source.

## 10. Acceptance checks

1. `POST /api/v1/search` on the compose stack returns at least 5 web hits for three different queries.
2. With scraping on, hits carry markdown.
3. SearXNG stopped and no key set: 503 with a sentence an operator understands.
4. The SDK's `SearchAsync` deserializes web, news and images.
