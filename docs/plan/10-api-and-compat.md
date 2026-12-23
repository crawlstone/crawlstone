# 10 API and Firecrawl compatibility

Owns the HTTP contracts of the native API and the compat facade, the API key feature and rate limits. Facts about the
SDK and Firecrawl's v2 come from `research/firecrawl.md` (R-fc); read its §1 (SDK) and §3 (traps) before compat work.

## 1. Rules for both APIs

- One internal request model. Both APIs map onto `ScrapeRequest`, `SearchRequest`, `CrawlRequest`, `BatchRequest`,
  `MapRequest` (§3) and render the same results. A rule lives in the service, never in an endpoint.
- JSON is camelCase, nulls are omitted, enums are strings. Dictionaries (headers, schema, webhook metadata) keep their
  keys as sent.
- Every response carries `X-Request-Id`, which is the id of the `RequestRecord`.
- A failure is one `CrawlstoneError` value: `Code`, `Message`, `Details`. `ErrorCatalog` maps each code to a native
  status and title and to a compat status. No endpoint picks a status itself.

### 1.1 Error catalog

| Code | Meaning | Native | Compat |
|---|---|---|---|
| `invalid_request` | validation, malformed JSON, bad regex, unsupported option | 400 | 400 |
| `unauthorized` | no key, unknown, expired or revoked key | 401 | 401 |
| `forbidden` | signed in, but not a member | 403 | 403 |
| `method_not_allowed` | the route exists, the method does not | 405 | 405 |
| `blocked_address` | the URL resolves to a refused address, or has a scheme other than http and https | 400 | 400 |
| `robots_denied` | robots.txt disallows the URL and the toggle is on | 403 | 403 |
| `not_found` | unknown job, page or file | 404 | 404 |
| `not_cached` | cache only, and no entry young enough | 404 | 404, `SCRAPE_NO_CACHED_DATA` |
| `idempotency_conflict` | the same idempotency key with another body | 409 | 400 (the SDK retries 409) |
| `timeout` | the request's own timeout passed | 408 | 408, `SCRAPE_TIMEOUT` |
| `too_large` | body over the limit | 413 | 413 |
| `unprocessable` | document cannot be parsed, action target missing, model answer does not fit the schema | 422 | 422 |
| `rate_limited` | key limit or full queue | 429 + `Retry-After` | 429 + `Retry-After` |
| `dns_failed`, `connection_failed`, `tls_failed` | the site cannot be reached | 502 | 422, since a retry by the SDK repeats the whole ladder |
| `llm_unavailable`, `search_unavailable` | not configured, or the provider failed | 503 | 503 with a configured provider, 400 without one |
| `unavailable` | Crawlstone is stopping and takes no new work; `Retry-After` says when to try again | 503 | 503 |
| `internal` | a bug | 500 | 500 |

## 2. Native API, `/api/v1`

Auth: `Authorization: Bearer <key>` or `X-Api-Key: <key>`. Errors: `application/problem+json` with `type`
(`https://crawlstone/errors/<code>` as an identifier), `title`, `status`, `detail`, `code`, `requestId`, and `errors`
(field to messages) for validation.

| Method and path | Does | Success |
|---|---|---|
| POST `/scrape` | one page, synchronous | 200 `ScrapeResult` |
| POST `/search` | web search, optional scraping | 200 `SearchResult` |
| POST `/map` | URL discovery | 200 `MapResult` |
| POST `/crawls` | start a crawl | 202 `JobReference`, `Location` |
| POST `/batches` | start a batch | 202 `JobReference`, `Location` |
| GET `/jobs?kind=&status=&after=&limit=` | jobs, newest first | 200 page of `JobSummary` |
| GET `/jobs/{id}` | state and counters | 200 `JobSummary` |
| GET `/jobs/{id}/pages?state=&after=&limit=&include=content` | pages of a job in order of discovery; with `state=completed` in the order they were completed | 200 page of `JobPageResult` |
| DELETE `/jobs/{id}` | cancel. Repeating it is fine. | 200 `JobSummary` |
| GET `/me` | the calling key: name, last four, limits, usage in the current window | 200 |

Lists: `limit` 1 to 200, default 50; answer `{ "items": [], "next": "<cursor>|null" }`. The cursor is opaque.
`include=content` caps a page of results at 10 MB and may return fewer items than `limit`.

### 2.1 Scrape request

```json
{
  "url": "https://example.org/docs",
  "formats": ["markdown", { "type": "screenshot", "fullPage": true }, { "type": "json", "schema": {}, "prompt": "" }],
  "content": { "mainOnly": true, "include": ["article"], "exclude": [".ads"], "removeBase64Images": true },
  "browser": { "mode": "auto", "waitForMs": 0, "waitForSelector": null, "mobile": false, "blockAds": true, "actions": [] },
  "request": { "headers": {}, "timeoutMs": 60000, "skipTlsVerification": false, "proxy": "auto",
               "country": null, "languages": [] },
  "cache": { "maxAgeMs": 172800000, "minAgeMs": null, "store": true },
  "documents": { "parse": true, "maxPages": null }
}
```

| Field | Rule |
|---|---|
| `url` | absolute http or https, at most 4,096 characters, no user info. A missing scheme becomes `https://`. The fragment is dropped, except `#!` and `#/`. |
| `formats` | default `["markdown"]`; a string is short for `{ "type": ... }`; at most one entry per type; 1 to 10 entries |
| format types | `markdown`, `html` (cleaned), `rawHtml`, `links`, `images`, `screenshot`, `json`, `summary` |
| `screenshot` | `fullPage` false, `quality` 1 to 100 (jpeg only), `format` `png` or `jpeg` (default png), `viewport` {width 240 to 3840, height 240 to 4320} |
| `json` | `schema` (JSON Schema object) or `prompt`, at least one |
| `content.include`, `exclude` | CSS selectors, at most 50 each. An invalid selector is `invalid_request`. `include` turns main content extraction off. |
| `browser.mode` | `auto` ladder, `always` starts at the browser, `never` stays on HTTP (then actions, waits and screenshots are `invalid_request`) |
| `browser.actions` | §2.3; at most 50; all waits together, `waitForMs` included, at most 60 s |
| `request.headers` | at most 50, 8 KB in total. `Host`, `Content-Length`, `Connection`, `Transfer-Encoding` and `Proxy-*` are refused. |
| `request.timeoutMs` | 1,000 to 300,000 |
| `request.proxy` | `auto`, `never`, `always`; `always` without a healthy proxy is `invalid_request` |
| `cache` | `40-jobs.md` §7 |
| unknown fields | `invalid_request` in the native API, so a typo is not silent |

### 2.2 Scrape result

```json
{
  "id": "…", "url": "https://example.org/docs", "finalUrl": "https://example.org/docs/", "statusCode": 200,
  "contentType": "text/html", "markdown": "# Docs", "links": [{ "url": "…", "text": "…" }], "images": [{ "url": "…", "alt": "…" }],
  "screenshot": { "url": "https://crawlstone.local/files/…", "expiresAt": "…" },
  "json": {}, "summary": "…",
  "actions": { "screenshots": [], "scrapes": [], "scripts": [], "pdfs": [] },
  "metadata": { "title": "Docs", "description": "…", "language": "en", "canonicalUrl": "…", "openGraph": {}, "meta": {} },
  "fetch": { "rung": "http", "cache": "miss", "cachedAt": null, "durationMs": 412,
             "attempts": [{ "rung": "http", "outcome": "ok", "reason": null, "statusCode": 200, "durationMs": 398 }] },
  "warnings": []
}
```

A target's 404 or 500 is a successful scrape with that `statusCode`. A format that failed while the page was fetched
(LLM not configured, model timeout) leaves its field out and adds a warning, unless it was the only format: then the
request fails with that format's error.

### 2.3 Actions

One model for both APIs, `type` decides: `wait` (`milliseconds` or `selector`), `click` (`selector`, `all`), `type`
(`text`, into the focused element, optional `selector` to focus first), `press` (`key`), `scroll` (`direction` up,
down, left, right; `amount` pixels, `viewport` or `max`; `selector`), `screenshot` (`fullPage`, `quality`,
`viewport`), `scrape`, `script` (`source`), `pdf` (`format`, `landscape`, `scale`). Compat names map: `write` is
`type`, `executeJavascript` is `script`. Semantics: `20-fetch-engine.md` §7.

### 2.4 Search, map, crawl, batch

- **Search request:** `{ query (1..500), limit 1..100 = 10, sources ["web"|"news"|"images"] = ["web"], timeRange
  day|week|month|year | { from, to }, country, language, includeDomains[], excludeDomains[], safeSearch bool=false,
  timeoutMs = 60000, scrape: <scrape request without url>|null }`. Result:
  `{ web: [], news: [], images: [], provider, warnings }`, items as in `50-search.md` §2.
- **Map request:** `{ url, search, sitemap include|skip|only, includeSubdomains = true, ignoreQueryParameters = true,
  limit 1..100000 = 5000, timeoutMs = 60000, useCache = true }`. Result `{ links: [{ url, title, description,
  lastModified }], warnings }`.
- **Crawl request:** `{ url, limit 1..10000 = 1000, maxDepth, includePaths[], excludePaths[], matchFullUrl, sitemap,
  entireDomain, subdomains, externalLinks, ignoreQueryParameters, delayMs, concurrency, scrape, webhook }`;
  `40-jobs.md` §4.
- **Batch request:** `{ urls 1..10000, ignoreInvalidUrls = false, concurrency, scrape, webhook }`.
- **Webhook:** `{ url, headers, metadata, events [started|page|completed|failed] = all }`.
- **`JobReference`:** `{ id, kind, status, url, invalidUrls }`.
- **`JobSummary`:** `{ id, kind, status running|completed|failed|cancelled, url, total, completed, failed, startedAt,
  finishedAt, expiresAt, error, warnings[] }`. `warnings` says how many pages were read without the job's actions.

## 3. Internal contracts

Records in the feature that owns the service. Names are fixed, since several slices use them.

```csharp
// Features/Scraping
public sealed record ScrapeRequest(Uri Url, IReadOnlyList<FormatRequest> Formats, ContentOptions Content,
    BrowserOptions Browser, RequestOptions Request, CacheOptions Cache, DocumentOptions Documents);
public interface IScraper { Task<ScrapeResult> ScrapeAsync(ScrapeRequest request, Caller caller, CancellationToken cancellationToken); }

// Infrastructure
public sealed record Caller(CallerKind Kind, Guid? KeyId, string Name);   // ApiKey, User, Job
public sealed class CrawlstoneException(CrawlstoneError error) : Exception;         // the one exception services throw on purpose
```

`FormatRequest` is an abstract record with one sealed record per type. A `FormatRequestConverter` reads strings and
objects. `ScrapeResult` holds bytes only as blob tokens.

## 4. API keys and rate limits

> **The code differs:** keys are not kept in memory, each request reads them (D24).

**Commands:** `IssueApiKey(Name, RequestsPerMinute?, ExpiresAt?)`, `RenameApiKey`, `ChangeApiKeyLimit`,
`RotateApiKey(Id, Grace = 24 h)`, `RevokeApiKey`. Issue and rotate return the clear key once, never through an event
or a log.

**`ApiKey` document:** `Id, Name, Hash, LastFour, PreviousHash, PreviousExpiresAt, RequestsPerMinute, ExpiresAt,
RevokedAt, CreatedAt, CreatedBy`. Unique index on `Hash`, index on `PreviousHash`. Names are unique among keys that
are not revoked. Rotating again while a previous key is still valid ends that one at once; the dialog says so.

**Scheme `ApiKey`:** read the header, check the checksum (rejects typos without a query), hash, look up through a
30-second memory cache that revoke and rotate evict. Constant-time comparison is not needed: the lookup is by hash of a
256-bit secret. Claims: key id, name, limit.

**Last used:** `ApiKeyUsage { Id, LastUsedAt, Requests }`, collected in memory and flushed every 10 s, never written per
request.

**Limits:** token bucket per key, partition `"{keyId}:{limit}"`, so a changed limit applies at once. Default
`Limits:RequestsPerMinute` = 300, `Limits:StatusRequestsPerMinute` = 1,500 for GET on jobs. A second limiter bounds
synchronous work at `Limits:ConcurrentScrapes` (default 16) with a queue of `Limits:QueuedScrapes` (default 200, oldest
first); queued time counts against the request's timeout.

## 5. Compat facade, `/v2`

### 5.1 Routes

> **The code differs:** `/v2/parse` is not built and answers 404.

| Route | Maps to | Notes |
|---|---|---|
| POST `/v2/scrape` | `IScraper` | `{ success, data }` |
| POST `/v2/search` | `ISearcher` | `data` is an object keyed by source; `id`, `creditsUsed`, `warning` |
| POST `/v2/map` | `ISiteMapper` | **both** `links` as objects and `data.links` as strings (R-fc §1.6) |
| POST `/v2/crawl`; GET, DELETE `/v2/crawl/{id}`; GET `/v2/crawl/{id}/errors`; GET `/v2/crawl/active` | jobs | |
| POST `/v2/batch/scrape`; GET, DELETE `/v2/batch/scrape/{id}`; GET `/v2/batch/scrape/{id}/errors` | jobs | scrape options are flattened at the top level |
| GET `/v2/concurrency-check` | browser and scrape slots | `{ success, current, max, concurrency, maxConcurrency }` |
| GET `/v2/team/credit-usage` | constants | top-level `remaining_credits`, `total_credits_used` and `data.remainingCredits`, `data.planCredits`: 1,000,000,000 as Crawlstone has no credits |
| GET `/v2/team/queue-status` | job counters | |
| POST `/v2/parse` | documents | multipart; `30-content.md` §7. In v1 only when the document slice has room, else roadmap. |
| any other `/v2/*` | | 404 `{ success: false, error: "Crawlstone does not support this endpoint" }` |

### 5.2 Shapes and defaults

> **The code differs:** `zeroDataRetention` keeps the page out of the cache and warns, it is not ignored silently
> (D46).

- **Reader.** `CompatJson` reads the body itself with its own options: unknown fields are ignored (the SDK sends
  `origin`), `formats`, `parsers`, `sources` and `categories` mix strings and objects, `webhook` is a string or an
  object, `waitFor` a number or a selector, `delay` may have a fraction, `enterprise` is anything.
- **Ignored silently:** `integration`, `origin`, `zeroDataRetention`, `auditMetadata`, `enterprise`, `lockdown`,
  `threatProtection`, `deduplicateSimilarURLs`. **Answered with a `warning`:** known options Crawlstone does not
  implement and that change the result (`profile`, `redactPII`, `onlyCleanContent`, crawl `prompt`). **400:** a format
  Crawlstone does not build (`changeTracking`, `branding`, `audio`, `video`, `product`, `menu`, `question`,
  `highlights`, `attributes`, `network`, `parse`), named in the message.
- **Defaults** that differ from the native API: none for scrape. Crawl: `limit` 10,000, `ignoreQueryParameters` false.
  Map: `ignoreQueryParameters` true, `includeSubdomains` true, `limit` 5,000.
- **`proxy`:** `basic` is `never`, `auto` is `auto`, `enhanced` and `stealth` are `always` when a healthy proxy exists
  and `auto` with a warning otherwise.
- **`parsers`:** absent or containing `pdf` parses documents, `[]` turns parsing off. `pdf.maxPages` maps to
  `documents.maxPages`. `mode: ocr` adds a warning.
- **`screenshot@fullPage`** as a string is accepted.
- **Document.** `markdown, html, rawHtml, summary, screenshot, warning` are strings; `links` and `images` **string
  arrays**; `json` any; `actions` as `{ screenshots, scrapes: [{url, html}], javascriptReturns: [{type, value}], pdfs
  }`; `metadata` flat: `title, description, language, keywords, robots, ogTitle, ogDescription, ogUrl, ogImage,
  ogSiteName, ogLocaleAlternate, sourceURL, url, statusCode, contentType, canonicalUrl, error, scrapeId, proxyUsed
  (basic|enhanced), cacheState (hit|miss), cachedAt, creditsUsed (int), numPages`, plus other meta tags by name. A
  known name wins over a meta tag of that name.
- **Job status.** Flat, no `data` envelope: `success, id, status, total, completed, creditsUsed, createdAt,
  completedAt, expiresAt, error, warning, next, data[]`. Status words exactly `scraping`, `completed`, `failed`, `cancelled`. `total`
  leaves failed pages out, so `completed == total` at the end. All counts are JSON integers. `data` holds fetched
  pages in the order they were completed, target errors included; pages that could not be fetched appear under `/errors`.
- **`next`.** Absolute. Built from `Crawlstone:PublicUrl` only when that has the same host as the request, otherwise
  from the request's own scheme and host after forwarded headers, because the SDK refuses another origin. `?skip=<n>`. A
  page of data holds at most 100 documents and 10 MB, at least one. `next` is present **only when a further document
  exists now**; the SDK follows it only once the job is done.
- **Errors.** `{ "success": false, "error": "<sentence>", "code": "<CODE>", "details": [] }` on every path:
  validation, malformed JSON, 401, 404, 405, 413, 429 and exceptions. Never problem details, never an empty body.
  `error` and `code` are always strings. `CompatErrors` is the only writer; an endpoint filter plus path-aware
  `UseStatusCodePages`, exception handler, limiter and key scheme use it.
- **Cancel** answers `{ "success": true, "status": "cancelled" }`; an unknown or finished job answers 404.
- **No redirects** under `/v2`: .NET drops the `Authorization` header on one. HTTPS redirection excludes `/v2` and
  `/api`.

### 5.3 Duplicate starts

P16. `JobStartFingerprint { Id = hash(key id, route, canonical body or idempotency key), JobId, ExpiresAt }`, inserted
in the transaction that starts the job; a unique violation loads the existing job and returns its id. Lifetime: 24 h
with a header, 10 s without one.

## 6. Edge cases

> **The code differs:** `Bearer` counts in any casing (D22).

- `Authorization: Bearer` with another scheme's casing, surrounding spaces, or a key from Firecrawl (`fc-…`): 401 with a
  message that names no detail.
- A body that is not JSON, an empty body, a JSON array, `"url": null`, `"formats": []` (treated as the default in
  compat, 400 in the native API).
- A caller that disconnects: the scrape is cancelled, its browser page closed, the record says `cancelled`.
- A scrape of a binary that is not a supported document: `unprocessable`, naming the content type.
- `timeout` smaller than the current queue wait: 408 without a fetch.
- IDN hosts are compared and stored in punycode and shown in Unicode.

## 7. Tests

- Alba test per route and per row of §1.1 for both facades (`70-testing.md` §4).
- `CompatErrorTests`: a theory over every error path that asserts the exact body members.
- `SdkContractTests` with the real package (`70-testing.md` §5).
- Key tests: issue once, hash only, rotate with grace, revoke evicts the cache, checksum, limit change applies.
- A snapshot of `/openapi/v1.json`, so a contract change is a reviewed diff.

## 8. Acceptance checks

1. `curl` with a key scrapes the test site through `/api/v1/scrape` and `/v2/scrape` and gets the same markdown.
2. The SDK's `ScrapeAsync`, `SearchAsync`, `MapAsync`, `CrawlAsync`, `BatchScrapeAsync` pass with releases 1.0.0 and
   latest.
3. No path under `/v2` returns a body without `success`.
4. A dashboard cookie gets 401 on `/api/v1`, an API key gets 401 on dashboard routes.
