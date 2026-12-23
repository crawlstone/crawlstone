# Firecrawl compatibility research (input for Crawlstone's plan)

Researched 2026-12-21. Sources: docs.firecrawl.dev (pages, `api-reference/v2-openapi.json`, `webhooks-openapi.json`,
`v1/api-reference/v1-openapi.json`) and the NuGet package `firecrawl-sdk` (nuspec license: **MIT**; 30 versions,
1.0.0..1.17.0, net8.0, only dependency System.Text.Json 9.0.3). No Firecrawl server source was opened.

Marks: **[R]** verified by running the SDK (1.0.0 and 1.17.0) against a local listener. **[C]** read from the decompiled
public package, not run. **[D]** from public docs. **[?]** unknown.

## 1. SDK (`firecrawl-sdk`)

### 1.1 Client [R/C]

- Namespace `Firecrawl`, class `FirecrawlClient`; models in `Firecrawl.Models`, exceptions in `Firecrawl.Exceptions`.
- Same constructor in every version:
  `FirecrawlClient(string? apiKey = null, string? apiUrl = null, TimeSpan? timeout = null, int maxRetries = 3, double backoffFactor = 0.5, HttpClient? httpClient = null)`
- Key: argument, else env `FIRECRAWL_API_KEY`. 1.0.0 throws `FirecrawlException` without one; from 1.7.1 the key is
  optional and no `Authorization` header is sent. No key format check (no `fc-` prefix needed).
- URL: argument, else env `FIRECRAWL_API_URL`, else `https://api.firecrawl.dev`. Trailing `/` trimmed; a path prefix
  works (`http://host/fire/` posts to `/fire/v2/scrape`) [R].
- A supplied `HttpClient` has its `BaseAddress` ignored [R]; then `timeout` is ignored and `HttpClient.Timeout` rules
  [C].
- Timeout default 5 min. Up to 1.14.3 it is `HttpClient.Timeout`; from 1.15.0 a per-attempt CTS that surfaces as
  `TaskCanceledException`. Timeouts are not retried [C].
- Headers: `Authorization: Bearer <key>`, `Accept: application/json`, POST `Content-Type: application/json; charset=utf-8`.
  Batch start adds `x-idempotency-key` when `IdempotencyKey` is set. No SDK User-Agent [R].
- Serialization: camelCase, nulls omitted, case-insensitive reads. Dictionary keys (schema, headers) are sent as
  written. From 1.7.1 every body built from options also carries `"origin":"dotnet-sdk@<v>"` [R]. **Unknown request
  fields must be accepted.**

### 1.2 Methods, wire, response types

All paths are **v2**. The SDK never calls v1 and has **no extract method** [C].

In every version from 1.0.0:

| Method(s) | Verb + path | SDK deserializes | Required, else throws |
|---|---|---|---|
| `ScrapeAsync(url, ScrapeOptions?)` | POST `/v2/scrape` | `{success,data:Document}` (+`error,code,details` from 1.14.2) | `data` |
| `StartCrawlAsync(url, CrawlOptions?)` | POST `/v2/crawl` | `{success,id,url}` | none (`CrawlAsync` needs `id`) |
| `GetCrawlStatusAsync(id)` | GET `/v2/crawl/{id}` | `{id,status,completed,total,creditsUsed,expiresAt,next,data:[Document]}` (flat, no envelope) | none |
| `CrawlAsync(url, opts, pollIntervalSec=2, timeoutSec=300)` | start + poll + `next` | `CrawlJob` | `id` from start |
| `CancelCrawlAsync(id)` | DELETE `/v2/crawl/{id}` | `Dictionary<string,object>` | a JSON object |
| `GetCrawlErrorsAsync(id)` | GET `/v2/crawl/{id}/errors` | `Dictionary<string,object>` | a JSON object |
| `StartBatchScrapeAsync(urls, BatchScrapeOptions?)` | POST `/v2/batch/scrape` | `{success,id,invalidURLs:[string]}` | none (`BatchScrapeAsync` needs `id`) |
| `GetBatchScrapeStatusAsync(id)` | GET `/v2/batch/scrape/{id}` | same shape as crawl status | none |
| `BatchScrapeAsync(...)` | start + poll + `next` | `BatchScrapeJob` | `id` |
| `CancelBatchScrapeAsync(id)` | DELETE `/v2/batch/scrape/{id}` | `Dictionary<string,object>` | a JSON object |
| `MapAsync(url, MapOptions?)` | POST `/v2/map` | **changed, see 1.6** | |
| `SearchAsync(query, SearchOptions?)` | POST `/v2/search` | `{success,data:{web[],news[],images[]}}` | `data` |
| `GetConcurrencyAsync()` | GET `/v2/concurrency-check` | `{current:int,max:int}` (missing gives 0) | none |
| `GetCreditUsageAsync()` | GET `/v2/team/credit-usage` | top level `remaining_credits,total_credits_used,billing_period_start,billing_period_end` | none |

The credit-usage shape does not match the documented cloud response (`data.remainingCredits`), so the SDK reads all
nulls from the cloud [R]. Crawlstone can emit both.

Added later (verbs/paths [C]):

| Since | Methods | Paths |
|---|---|---|
| 1.1.0 | `ParseAsync(ParseFile, ParseOptions?)` | POST `/v2/parse`, multipart: `options` (JSON string), `file`; `{success,data:Document}` |
| 1.3.0 | 8 monitor methods | `/v2/monitor[...]` (GET, POST, PATCH, DELETE) |
| 1.8.0 | paper search/read/related, `SearchGitHubAsync` (obsolete) | GET `/v2/search/research/...` |
| 1.14.0 | `ListAgentsAsync` | GET `/v2/agent` |
| 1.14.1 | `GetParseFormatsAsync` | GET `/v2/parse/formats`; `{success,data:{formats:[]}}` |
| 1.15.0 | `StartAgentAsync/GetAgentStatusAsync/AgentAsync/CancelAgentAsync` | POST/GET/DELETE `/v2/agent[/{id}]`; status done = `completed`/`failed`/`cancelled` |
| 1.15.0 | `InteractAsync`, `StopInteractiveBrowserAsync` | POST/DELETE `/v2/scrape/{id}/interact` |
| 1.15.1 | `DeveloperSearchAsync` | POST `/v2/search/developer` |
| 1.16.0 | `LookupProteinAsync` | GET `/v2/search/research/proteins` |

### 1.3 Request property names [R]

All optional, sent only when set.

- **ScrapeOptions**: `formats` (strings or objects), `headers`, `includeTags`, `excludeTags`, `onlyMainContent`,
  `timeout`, `waitFor` (int only), `mobile`, `parsers`, `actions` (free dictionaries), `location{country,languages}`,
  `skipTlsVerification`, `removeBase64Images`, `blockAds`, `proxy` (string), `maxAge` (long), `storeInCache`,
  `integration`; later versions add `checkPromptInjection`, `redactPII`, `auditMetadata` [C].
- Typed format helpers [C]: `JsonFormat{type:"json",prompt,schema}` (+`checkPromptInjection`), `QuestionFormat{type:"question",question}`,
  `HighlightsFormat{type:"highlights",query}`, `QueryFormat{type:"query",prompt,mode}` (obsolete), `VideoFormat`,
  `PdfParser{type:"pdf",mode,maxPages,pages,blocks,pageMarkers}` (1.13.0+).
- **CrawlOptions**: `prompt`, `excludePaths`, `includePaths`, `maxDiscoveryDepth`, `sitemap`, `ignoreQueryParameters`,
  `deduplicateSimilarURLs`, `limit`, `crawlEntireDomain`, `allowExternalLinks`, `allowSubdomains`, `delay` (**int** s),
  `maxConcurrency`, `webhook` (string or `{url,headers,metadata,events}`), `scrapeOptions`, `regexOnFullURL`,
  `zeroDataRetention`, `integration`.
- **BatchScrapeOptions**: `urls` plus `webhook`, `appendToId`, `ignoreInvalidURLs`, `maxConcurrency`,
  `zeroDataRetention`, `integration`. `Options` (ScrapeOptions) is **flattened to the top level** [R].
- **MapOptions**: `search`, `sitemap`, `includeSubdomains`, `ignoreQueryParameters`, `limit`, `timeout`, `integration`,
  `location`, `ignoreCache` (+`auditMetadata` 1.10.1+).
- **SearchOptions**: `sources`, `categories` (strings or objects), `limit`, `tbs`, `location` (string),
  `ignoreInvalidURLs`, `timeout`, `scrapeOptions`, `integration`, `country`, `enterprise` (**bool in 1.0.0, string[]
  later**); later `includeDomains`, `excludeDomains`, `highlights` [C].

### 1.4 Response types (what must type-check)

Every property is nullable and unknown properties are ignored; a **wrong JSON type throws raw `JsonException`** [R].

- **Document**: `markdown,html,rawHtml,summary,screenshot,warning` string; `links`, `images` **string[]** (objects throw
  [R]); `metadata` object with any values (arrays fine [R]); `json,audio,actions,changeTracking,branding` any.
  Later [C]: `video,answer,highlights` string, typed `product`, `menu`, `pages`, `blocks`.
- **Job**: `completed,total,creditsUsed` int (`"2"` throws [R]); `status,expiresAt,next` string.
- **SearchData**: web `{url,title,description,position:int,category,markdown,html,rawHtml,links:string[],screenshot,metadata,answer}`
  (+`highlights`); news adds `snippet,date` (string), `imageUrl`; images `{title,imageUrl,imageWidth:int,imageHeight:int,url,position}`.
  `data` as an array (v1 shape) throws [R].
- Non-JSON 200 throws `JsonException` [R].

### 1.5 Polling, pagination, errors

- Done statuses are exactly `completed`, `cancelled`, `failed` (case-sensitive; anything else polls until
  `JobTimeoutException`) [R]. A failed job is **returned**, not thrown; a status `error` field is dropped [R].
- `next` is followed only after a done status, until it is null/empty; pages' `data` is appended; final `Next=null` [R].
  Only `data` and `next` of later pages are used [C].
- `next` must be **absolute** with the same scheme, host and port as `apiUrl`, else `FirecrawlException`. A relative
  `/v2/...` also throws on Linux (parsed as `file://`) [R].
- There is no empty-page guard: a `next` that never disappears loops forever [C].

| Response | SDK behaviour [R] |
|---|---|
| 401 | `AuthenticationException`, no retry |
| 429 | `RateLimitException`, **no retry**, `Retry-After` ignored |
| 400,402,403,404,405,406,407, 410..499 (except 429) | `FirecrawlException(StatusCode)`, no retry |
| **408, 409**, 5xx, 3xx without follow | retried `maxRetries` times (default 4 attempts, waits 0.5/1/2 s), then `FirecrawlException` |
| connection error | retried, then `FirecrawlException("Request failed: ...")` |
| 200 `success:false` + `error` on scrape | 1.14.2+: throws with `StatusCode=200`. Older: only throws if `data` is absent |
| 200 `success:false` on other calls | ignored; throws only if a required `data`/`id` is missing |

- Message = string `error`, else string `message`, else `HTTP <n> error`. `ErrorCode` = string `code` (non-string is
  dropped). `details` is **not** read on non-2xx. An object-valued `error` loses the message [R].
- POSTs are retried too: a 5xx after a crawl was created makes duplicate jobs (only batch has an idempotency key) [C].

### 1.6 Wire changes between versions

1.0.0 vs 1.17.0 for the shared methods: request bodies identical except `origin` [R]. Differences:

| Change | From | Detail |
|---|---|---|
| `origin` in bodies, keyless allowed | 1.7.1 | [R] |
| `success:false` on scrape throws | 1.14.2 | [R] |
| **Map response** | **1.14.3** | before: reads `data.links` as `string[]`; after: top-level `links` as `[{url,title,description}]` [R] |
| `enterprise` bool to string[] | between 1.0.0 and 1.9.1 | [C] |

**One map body serves all versions** [R]: `{"success":true,"links":[{"url":"..."}],"data":{"links":["..."]}}`.
The documented cloud shape alone makes 1.0.0..1.14.2 throw "Map response contained no data"; string links at top level
make 1.14.3+ throw.

## 2. API v2 [D]

Base `/v2`, bearer auth. Success is `{success:true,...}`; every error is
`{success:false,error:string,code?,details?,jobId?}`.

### 2.1 Endpoints

| Endpoint | Purpose | SDK |
|---|---|---|
| POST `/scrape`; GET `/scrape/{jobId}` | one page; fetch result by id | POST only |
| POST `/search` | search, optional scrape of hits | yes |
| POST `/crawl`; GET/DELETE `/crawl/{id}`; GET `/crawl/{id}/errors` | crawl job | yes |
| GET `/crawl/active`; POST `/crawl/params-preview` | running crawls; prompt to options | no |
| POST `/map` | URL list | yes |
| POST `/batch/scrape`; GET/DELETE `/batch/scrape/{id}`; GET `.../errors` | batch job | yes, not errors |
| POST `/extract`; GET `/extract/{id}` | LLM extraction, **deprecated; docs say removed 2026-12-17** | no |
| GET `/team/credit-usage[/historical]`, `/team/token-usage`, `/team/queue-status`, `/team/activity` | account | credit-usage |
| `/agent`, `/monitor`, `/parse`, `/interact`, `/browser/profiles`, `/search/research|developer|gov`, `/feedback` | cloud extras | partly |

`/v2/concurrency-check` (SDK uses it) is not in the OpenAPI file [?].

### 2.2 Scrape request

| Field | Type | Default / limits |
|---|---|---|
| `url` | string uri | required |
| `formats` | (string or object)[] | `["markdown"]` |
| `onlyMainContent` | bool | true (deterministic, no LLM) |
| `onlyCleanContent` | bool | false (beta LLM cleanup) |
| `includeTags`, `excludeTags` | string[] | CSS selectors/tags against the original DOM |
| `maxAge` | int ms | 172800000 (2 d); values over 604800000 (7 d) silently capped; 0 = fresh |
| `minAge` | int ms | unset; set = cache only, miss gives 404 `SCRAPE_NO_CACHED_DATA`; 1 = any age |
| `storeInCache` | bool | true |
| `headers` | object | sent to target (cookies, UA) |
| `waitFor` | int 0..60000 or CSS selector | 0; on top of automatic smart wait |
| `mobile` | bool | false |
| `viewport` | {width 240..7680, height 240..4320} | |
| `colorScheme` | light, dark | |
| `dismissCookies`, `dismissPopups` | bool | |
| `includeFrames` | bool or "auto" | |
| `skipTlsVerification` | bool | **false per OpenAPI** |
| `timeout` | int ms | 60000; 1000..300000 |
| `timeoutBehavior` | fail, return-partial | fail |
| `parsers` | "pdf","image" or objects | `["pdf","image"]`; a given list replaces it; `[]` turns parsing off |
| `actions` | object[] | max 50; wait total incl. `waitFor` max 60 s |
| `location` | {country, languages[]} | country US |
| `removeBase64Images` | bool | true (markdown only, alt text stays) |
| `blockAds` | bool | true (ads and cookie popups) |
| `proxy` | basic, enhanced, auto | auto: retry via enhanced on target 401/403/429; deprecated. `stealth` still appears as a legacy value |
| `lockdown`, `webBotAuth`, `checkPromptInjection`, `zeroDataRetention` | bool | false |
| `redactPII` | bool or {mode,entities,replaceStyle} | false |
| `profile` | {name, saveChanges=true} | |
| `threatProtection`, `auditMetadata`, `alexandria`, `domainTools`, `toolDetail` | | cloud-only, accept and ignore/reject |

PDF parser object: `{type:"pdf", mode:"fast|auto|ocr" (auto), maxPages:1..10000, pages, blocks, pageMarkers: bool}`.
`rawBase64` and downloads are limited to 50 MB.

### 2.3 Formats

| Format | Object options | Response field in `data` |
|---|---|---|
| `markdown` | `includeLinks`=true, `includeImages`=true, `sourcePreference` [html-conversion, markdown-direct] | `markdown` |
| `html` (cleaned), `rawHtml`, `rawBase64` | | same name |
| `summary` | | `summary` |
| `links` | `includeText`=false adds `linksWithText[{url,text}]` | `links` string[] |
| `images` | `detailed`, `enrich`, `dedupe` none/visual | `images` string[], `imageDetails` |
| `screenshot` | `fullPage`=false, `quality` 1..100, `viewport`, `selector`, `clip{x,y,width,height}`, `format` png/jpeg/webp (png), `settleAnimations`=true | `screenshot` URL, expires 24 h |
| `json` | `schema` (JSON Schema), `prompt` | `json` |
| `changeTracking` | `modes` [git-diff,json], `compareBy` [content,etag] (content), `schema`, `prompt`, `tag` | `changeTracking` |
| `attributes` | `selectors[{selector,attribute}]` | `attributes[{selector,attribute,values[]}]` |
| `branding` | | `branding{colorScheme,logo,colors,fonts,typography,spacing,components,...}` |
| `emails`, `phoneNumbers` | | string[] |
| `parse` | `rules` (CSS selector map) | `parsed` |
| `network` | `urls` (1..10 globs) | `network[{url,status,contentType,body,encoding}]` |
| `question`, `highlights` | `question`; `query`,`maxCharacters` | `answer`; `highlights` |
| `product`, `menu`, `audio`, `video` | | same name |

v1-style `screenshot@fullPage` is used by v1 only. Change tracking: `{previousScrapeAt|null, changeStatus:new|same|changed|removed,
visibility:visible|hidden, contentHash, checks, diff{text,json{files[].chunks[].changes[]}}, json}`; bypasses the cache.

### 2.4 Actions

| type | Fields |
|---|---|
| `wait` | exactly one of `milliseconds`, `selector` (selector wait 30 s) |
| `click` | `selector`*, `all`=false |
| `write` | `text`* (into focused element) |
| `press` | `key`* |
| `scroll` | `direction` up/down/left/right (down), `selector`, `amount` px 1..100000 / "viewport" / "max", `maxScrolls` 1..50 (1) |
| `screenshot` | as the screenshot format |
| `scrape` | none |
| `executeJavascript` | `script`* |
| `pdf` | `format` A0..A6, Letter(default), Legal, Tabloid, Ledger; `landscape`=false; `scale`=1 |

Result `data.actions{screenshots[url], scrapes[{url,html}], javascriptReturns[{type,value}], pdfs[url],
outcomes[{index,type,status:applied|failed|skipped,durationMs,error?}]}`. Actions on a PDF URL fail.

### 2.5 Document and metadata

`data`: the format fields above plus `actions`, `metadata`, `warning`.

`metadata`: `title`, `description`, `language`, `keywords` (each string **or** array), `ogLocaleAlternate[]`,
`sourceURL` (requested), `url` (final), `statusCode` (target's), `contentType`, `etag`, `error`, `canonicalUrl`,
`author`, `alternates[{href,hreflang,type,title}]`, `headings[{level,text}]` (max 500), `jsonLd[]`, `markdownSource`,
`numPages`, `totalPages`, `partial`, `timedOutFormats`, `concurrencyLimited`, `concurrencyQueueDurationMs`, `provider`,
plus any other meta tag by name. Seen in examples:
`robots, ogTitle, ogDescription, ogUrl, ogImage, ogSiteName, scrapeId, proxyUsed (basic|enhanced), cacheState (hit|miss), cachedAt, creditsUsed`.

A target 404/500 is still API 200 `success:true` with `metadata.statusCode` set.

```json
POST /v2/scrape  {"url":"https://example.org/a","formats":["markdown",{"type":"screenshot","fullPage":true}]}
200 {"success":true,"data":{"markdown":"# A","screenshot":"https://crawlstone.local/files/x.png",
     "metadata":{"title":"A","sourceURL":"https://example.org/a","url":"https://example.org/a","statusCode":200,
                 "contentType":"text/html","cacheState":"miss","creditsUsed":1}}}
408 {"success":false,"code":"SCRAPE_TIMEOUT","error":"Request timed out"}
```

### 2.6 Search

| Field | Type | Default / limits |
|---|---|---|
| `query`* | string | max 500 chars |
| `limit` | int | 10; 1..100; per source |
| `sources` | "web","news","images" (+papers, alexandria) or `{type,tbs?,location?}` | web |
| `categories` | string[] or `{type}[]` (not mixed) | research, pdf, developer, gov (developer/gov must be alone; `github` removed, 400) |
| `includeDomains`, `excludeDomains` | hostnames | exclude wins for subdomains |
| `tbs` | qdr:h/d/w/m/y, `cdr:1,cd_min:M/D/YYYY,cd_max:...`, `sbd:1` | |
| `date` | {from,to} ISO | not together with `tbs` |
| `location`, `country` | string; ISO code | country US |
| `safe` | bool | unfiltered |
| `timeout` | int ms | 60000 |
| `ignoreInvalidURLs` | bool | false |
| `highlights` | bool or {maxCharacters} | true |
| `scrapeOptions` | scrape options | none; when set, hits carry document fields |
| `enterprise`, `lane`, `domainTools` | | cloud-only |

Response `{success, data:{web[],news[],images[]}, warning?, id, creditsUsed}`. web: `url,title,description,position,category?`
+ document fields; news: `title,snippet,url,date,imageUrl,position` + document fields; images:
`title,imageUrl,imageWidth,imageHeight,url,position`. Errors 400, 408, 429, 500.

```json
POST /v2/search {"query":"crawlstone stone","limit":2,"sources":["web","news"]}
200 {"success":true,"id":"<uuid>","creditsUsed":2,"data":{
  "web":[{"url":"https://example.org","title":"Crawlstone","description":"A rock","position":1}],
  "news":[{"title":"Find","snippet":"...","url":"https://example.org/n","date":"2 days ago","position":1}]}}
```

### 2.7 Crawl

| Field | Type | Default / meaning |
|---|---|---|
| `url`* | uri | |
| `prompt` | string | LLM generates options; explicit ones win; response adds `promptGeneratedOptions`, `finalCrawlerOptions` |
| `limit` | int | 10000 |
| `maxDiscoveryDepth` | int | none; link hops; root and sitemap pages are 0; pages at max are scraped, links not followed |
| `includePaths`, `excludePaths` | regex[] | match **pathname**; RE2/Rust syntax (no look-around/backrefs), bad pattern 400; max 1000 each and combined, 2000 chars each, 100000 total. Start URL is also checked (mismatch can give 0 pages) |
| `regexOnFullURL` | bool | false; true matches full URL with query |
| `sitemap` | skip, include, only | include; only = sitemap + start URL, no link discovery |
| `ignoreQueryParameters` | bool | false |
| `deduplicateSimilarURLs` | bool | default [?] (SDK and params-preview only) |
| `crawlEntireDomain` | bool | false = only child paths of the start URL |
| `allowSubdomains` | bool | false |
| `allowExternalLinks` | bool | false; one hop only; external homepages skipped (error `EXTERNAL_LINK`) |
| `delay` | number **seconds** | none; forces concurrency 1 |
| `maxConcurrency` | int | team limit |
| `ignoreRobotsTxt`, `robotsUserAgent` | bool; string | false (enterprise). robots.txt respected |
| `scrapeOptions`, `webhook`, `zeroDataRetention` | | |

Start: `{success,id,url}` (`url` = status URL). Status: `status` scraping|completed|failed|cancelled, `total`,
`completed`, `creditsUsed`, `expiresAt`, `createdAt`, `completedAt`, `duration`, `next?`, `data[]`.

- `total` = done + active + queued, failed excluded, so `completed == total` at the end even with failures.
- `next`: responses cap at 10 MB (`?skip=N`); also emitted while status is not completed, **even on failed/cancelled
  with nothing left**. Docs tell clients to stop on an empty page; the SDK does not.
- `data` includes pages whose target returned 4xx/5xx. `/errors` = `{errors:[{id,timestamp,url,error,code?}],
  robotsBlocked:[url]}` holds fetch failures and robots blocks.
- DELETE: `{"status":"cancelled"}`; 404 unknown job. Results expire **24 h after completion** (crawl and batch).
- `/crawl/active`: `{success,crawls:[{id,teamId,url,options}]}`.
- `params-preview`: `{url,prompt(max 10000)}` to `{success,data:{url,includePaths,excludePaths,maxDepth,
  maxDiscoveryDepth,crawlEntireDomain,allowExternalLinks,allowSubdomains,sitemap,ignoreQueryParameters,
  deduplicateSimilarURLs,delay,limit,...}}`.

```json
POST /v2/crawl {"url":"https://example.org/docs","limit":20,"excludePaths":["^/docs/old"],"scrapeOptions":{"formats":["markdown"]}}
200 {"success":true,"id":"<uuid>","url":"https://crawlstone.local/v2/crawl/<uuid>"}
GET  -> {"success":true,"status":"completed","total":2,"completed":2,"creditsUsed":2,"expiresAt":"2026-12-22T10:00:00Z",
         "data":[{"markdown":"# One","metadata":{"sourceURL":"https://example.org/docs","statusCode":200}}]}
GET /errors -> {"errors":[],"robotsBlocked":["https://example.org/docs/private"]}
DELETE -> {"status":"cancelled"}
POST /v2/crawl/params-preview {"url":"https://example.org","prompt":"only the blog"} -> {"success":true,"data":{"includePaths":["blog/.*"]}}
```

### 2.8 Batch scrape

Request = `urls`* + every scrape field at top level + `webhook`, `maxConcurrency`, `ignoreInvalidURLs` (false),
`appendToId` (add to an existing batch; in the SDK, absent from the OpenAPI file [?]); header `x-idempotency-key`.
Start `{success,id,url,invalidURLs}`; status/errors/cancel as crawl. 402, 429, 500.

```json
POST /v2/batch/scrape {"urls":["https://example.org/1","nope"],"ignoreInvalidURLs":true,"formats":["markdown"]}
200 {"success":true,"id":"<uuid>","url":"https://crawlstone.local/v2/batch/scrape/<uuid>","invalidURLs":["nope"]}
DELETE -> {"status":"cancelled"}
```

### 2.9 Map

| Field | Type | Default |
|---|---|---|
| `url`* | uri | |
| `search` | string | orders by relevance |
| `sitemap` | skip, include, only | include |
| `includeSubdomains` | bool | true |
| `ignoreQueryParameters` | bool | **true** (crawl: false) |
| `ignoreCache` | bool | false (sitemaps cached up to 7 d) |
| `limit` | int | 5000, max 100000 |
| `timeout` | int ms | none |
| `location` | object | US |

Response `{success,links:[{url,title?,description?}],warning?}`; warning when crawl-only fields are sent. 402, 408
("Map timed out"), 429, 500.

```json
POST /v2/map {"url":"https://example.org","search":"pricing","limit":10}
200 {"success":true,"links":[{"url":"https://example.org/pricing","title":"Pricing"}]}
```

### 2.10 Extract (deprecated) and account

`/extract`: `{urls*,prompt,schema,enableWebSearch=false,ignoreSitemap=false,includeSubdomains=true,showSources=false,
scrapeOptions,ignoreInvalidURLs=true}`; start `{success,id,invalidURLs}`; status `{success,data,status:
processing|completed|failed|cancelled,expiresAt,tokensUsed}`. Low priority: no SDK method, successor is `/agent`.

```json
POST /v2/extract {"urls":["https://example.org"],"schema":{"type":"object"}} -> {"success":true,"id":"<uuid>"}
GET  /v2/extract/<uuid> -> {"success":true,"status":"completed","data":{}}
GET  /v2/team/credit-usage -> {"success":true,"data":{"remainingCredits":100,"planCredits":100,"billingPeriodStart":null,"billingPeriodEnd":null}}
GET  /v2/team/queue-status -> {"success":true,"jobsInQueue":0,"activeJobsInQueue":0,"waitingJobsInQueue":0,"maxConcurrency":10}
```

### 2.11 Webhooks

Config: string URL (SDK allows) or `{url (HTTPS),headers,metadata,events:["started","page","completed","failed"]}`, default all.

| Event | `success` | `data` |
|---|---|---|
| `crawl.started`, `batch_scrape.started` | true | `[]` |
| `crawl.page`, `batch_scrape.page` | per page | `[Document]`; failure: `[{metadata:{sourceURL}}]` + top `error` |
| `crawl.completed`, `batch_scrape.completed` | always true (also cancelled/all failed) | `[]` |
| `extract.*`, `agent.*`, `monitor.*` | | cloud extras |

No `crawl.failed` / `batch_scrape.failed`. Body: `{success,type,id,webhookId,data,metadata,error?}`.
Header `X-Firecrawl-Signature: sha256=<hex HMAC-SHA256 of the raw body>` with a per-account secret.
Receiver must answer 2xx within 10 s; retries after 1, 5, 15 min, then failed.

```json
{"success":true,"type":"crawl.page","id":"<job>","webhookId":"<delivery>","data":[{"markdown":"# One","metadata":{"statusCode":200}}],"metadata":{"env":"test"}}
```

### 2.12 Status codes, limits, expiry

| HTTP | Meaning | Docs say retry |
|---|---|---|
| 400 | validation (`details`), invalid URL, bad regex, unsupported option | no |
| 401 | `Unauthorized: Invalid token` | no |
| 402 | `Payment Required: Insufficient credits`; crawl pre-checks `limit` and may lower it | no |
| 403 | forbidden, `UNSUPPORTED_SITE`, prompt injection | no |
| 404 | unknown job/path, `SCRAPE_NO_CACHED_DATA` | no |
| 408 | exceeded `timeout` (includes queue wait) | yes |
| 409 | conflict / already finished / duplicate request | no (SDK retries anyway) |
| 413, 422 | too large; schema/extraction, `SCRAPE_MARKDOWN_NOT_AVAILABLE` | no |
| 429 | `Rate limit exceeded` or `Concurrency limit reached`; queue full | yes, honour `Retry-After` |
| 500, 502, 503, 504 | server side | yes |

- Only `Retry-After` (seconds) is documented. `X-RateLimit-*` headers: [?] (none documented).
- Per-minute limits are per team (free: scrape/map/search 10, crawl 2, status 500). Excess concurrency queues; time
  queued counts against `timeout`. Self-hosted Crawlstone needs no credits: report `creditsUsed` (1 per page) as an int.

### 2.13 v1 (not used by this SDK; older clients do) [D]

| Topic | v1 |
|---|---|
| Paths | `/v1/scrape, crawl, map, search, batch/scrape, extract, crawl/active`, also `deep-research`, `llmstxt` |
| Formats | strings only: markdown, html, rawHtml, links, screenshot, screenshot@fullPage, json, changeTracking; options in `jsonOptions{schema,systemPrompt,prompt}`, `changeTrackingOptions` |
| Scrape defaults | `timeout` 30000, `maxAge` 0, `parsePDF` true |
| Crawl | `maxDepth` 10, `ignoreSitemap` false, `allowBackwardLinks` false (renamed `crawlEntireDomain`) |
| Map | `ignoreSitemap`, `sitemapOnly`; response `links` = string[] |
| Search | `limit` 5; response `data` = **flat array** |

## 3. Compat traps

1. **Map**: emit both `links` (objects) and `data.links` (strings), or half the SDK versions break [R].
2. `next` must be absolute and match the client's `apiUrl` scheme/host/port: build it from the incoming Host and
   `X-Forwarded-Proto/Host` (TLS-terminating proxy gives `http` otherwise) or from a configured public URL [R].
3. Emit `next` only when more documents really exist, and never for an empty page. Copying the cloud's "next while not
   completed" risks an endless loop on failed/cancelled jobs [C].
4. Status strings exactly `scraping`, `completed`, `failed`, `cancelled`. A `queued` job reports `scraping` [R].
5. 408, 409 and 5xx are retried 3 times, POSTs included. A slow scrape returning 408 is fetched up to 4 times; a 500
   after job creation duplicates jobs. Return 4xx (not 409) for permanent failures, and dedupe or create jobs atomically
   [R/C].
6. 429 is never retried by the SDK: queue internally rather than rejecting bursts [R].
7. A server redirect (http to https) is a trap: .NET drops `Authorization` on redirect, giving 401 [?, not run here].
8. `links`/`images` are string arrays; counts are JSON integers, not strings or floats; `date` is a string; `code` is a
   string; `error` is a string, never ProblemDetails or an object. ASP.NET default validation/401/404 responses must be
   replaced by `{success:false,error,code?}` [R].
9. ASP.NET strictness: accept unknown fields (`origin`, `integration`, ...), case-sensitive names like `invalidURLs`,
   `regexOnFullURL`, `deduplicateSimilarURLs`; `formats`, `parsers`, `sources`, `categories` mix strings and objects;
   `waitFor` int or string; `webhook` string or object; `enterprise` bool or array; `delay` may be fractional from other
   clients. Request dictionaries (`headers`, `schema`, webhook `metadata`) keep their key casing.
10. Batch scrape options arrive flattened at the top level, not under `options`/`scrapeOptions` [R].
11. Search `data` is an object keyed by source, even for web only [R].
12. Scrape of a target 404 is API 200 with `metadata.statusCode=404`; API 4xx/5xx mean Crawlstone failed. Keep
    `success:true` with `data` on success, since new SDKs throw on `success:false` + `error` even at 200 [R].
13. Job status and cancel/errors bodies must be JSON objects (not 204 or arrays) [R].
14. `concurrency-check` and `credit-usage`: emit `{success,current,max,concurrency,maxConcurrency}` and both
    `remaining_credits` and `data.remainingCredits` (cloud concurrency shape [?]).
15. `screenshot`, `actions.screenshots`, `pdfs` are URLs (24 h), not base64: Crawlstone needs a fetchable file route.
    Its auth model is a Crawlstone choice (cloud URLs are fetchable without the API key, inferred [?]).
16. Defaults that change behaviour: `maxAge` 2 days (v2) vs 0 (v1), `onlyMainContent` true, `removeBase64Images` true,
    `blockAds` true, map `ignoreQueryParameters` true but crawl false, crawl is child-paths-only.
17. Retry backoff is ~3.5 s total and the client timeout is 5 min per attempt; server `timeout` max is 300 s.
