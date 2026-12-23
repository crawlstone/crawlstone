# 40 Jobs, map, cache, webhooks

Crawl and batch jobs, URL discovery, the page cache and webhook delivery. Evidence for the storage and messaging
choices: `research/stack.md` §3.

## 1. Model

**Events** on the job's stream (`Features/Jobs/Events`): `JobStarted(Kind, Url?, Request, ExpiresAt?)`,
`JobCompleted(Total, Completed, Failed)`, `JobFailed(Reason)`, `JobCancelled(By)`. `Request` is the native request
record as stored JSON; a new optional field must keep old events readable.

**Documents:**

| Document | Fields | Indexes |
|---|---|---|
| `Job` (inline projection) | `Id, Kind, Status, Url, Host, Request, KeyId, StartedBy, StartedAt, FinishedAt, ExpiresAt, Error, Total, Completed, Failed` | `(StartedAt)`, `(Status)`, `(KeyId)` |
| `JobProgress` | `Id = JobId, Discovered, Pending, Dispatched, Completed, Failed, Skipped, Status, LastProgressAt` | |
| `JobPage` | `Id, JobId, Ordinal, Url, UrlKey, Depth, State, Attempts, StatusCode, Title, Rung, DurationMs, Error, ErrorCode, ResultBlob, FetchedAt` | **unique `(JobId, UrlKey)`**, `(JobId, Ordinal)`, `(JobId, State)` |
| `JobStartFingerprint` | `10-api-and-compat.md` §5.3 | |

`JobPage.State`: `Pending`, `Dispatched`, `Completed`, `Failed`, `Skipped` (robots, filters found late), `Cancelled`.
`UrlKey` is the SHA-256 of the normalized URL (§5). `ResultBlob` points at the brotli JSON of the `ScrapeResult`.

## 2. How a job runs

> **The code differs:** `JobCancellation` became `RunningPages`, and long waits have a queue of their own, `job-pages-
> waiting`.

```
StartCrawl / StartBatch ─► transaction: JobStarted, JobProgress, first JobPages ─► dispatch window
                                                                                     │ ScrapeJobPage(JobId, PageId), durable
        ┌────────────────────────────────────────────────────────────────────────────┘
        ▼
  handler: load page and job ─► stop unless Dispatched and Running
        ─► IScraper.ScrapeAsync (no transaction open)
        ─► CompleteJobPage: one transaction under the job lock
              1. lock the job: pg_advisory_xact_lock(hash(JobId))
              2. reload JobProgress and the page; stop when the page is not Dispatched
              3. store the result blob, set the page's state and facts
              4. crawl: insert discovered URLs not yet known, up to the limit
              5. update the counters
              6. dispatch: while Dispatched < window and Pending > 0, take the lowest ordinal,
                 set Dispatched, publish ScrapeJobPage through the outbox
              7. Pending = 0 and Dispatched = 0: append JobCompleted, publish the webhook event
```

Rules that make this correct:

- **Rows are the truth, messages only carry work.** A message for a page that is no longer `Dispatched` does nothing, so
  a repeated delivery is harmless.
- **Every counter change happens under the job lock.** Children are inserted in the transaction that completes their
  parent, so an intermediate state never reads as finished, and exactly one transaction sees both counts reach 0.
- **The window** is the job's concurrency: request `concurrency`, else `Jobs:DefaultConcurrency` (5), at most
  `Jobs:MaxConcurrency` (20); 1 when a delay is set. The window, not the queue, gives fairness between jobs: a job of
  10,000 pages never holds more than its window.
- **Queue:** durable local queue `job-pages` with `Jobs:Workers` (default 8) parallel messages. Execution timeout of the
  handler: the page's scrape timeout plus 60 s.
- **The model** is called outside a job's worker: a page that waits for it holds no worker of other jobs.
  `Llm:ConcurrentPages` (16) pages are read at once, half of them for jobs.
- **Handler failures** never dead-letter a page: the handler catches a `CrawlstoneException` and records the page as
  failed. An unexpected exception retries twice with a cool-down (1 s, 10 s), then a last-resort policy records it as
  failed with code `internal`.
- **Retries of a page:** the ladder has already tried its rungs. `connection_failed` and `timeout` get one more
  attempt at the end of the queue (new ordinal), nothing else does.
- **Sweep** (`JobSweep`, every minute): a running job with no progress for 10 minutes and no in-flight page in this
  process gets its `Dispatched` pages published again. It also runs the finish check, expires jobs and is safe to run
  twice.
- **Restart:** durable messages come back by themselves in `Solo` mode. The sweep covers the rest.
- **Cancel** (`CancelJob`): under the lock, append `JobCancelled`, set open pages to `Cancelled`, counters to match, and
  cancel the job's `CancellationTokenSource` in `JobCancellation` (an in-process registry), which stops running fetches.
  Pages fetched so far stay readable.
- **Failed:** only when the start URL of a crawl could not be fetched and nothing else was discovered, or when every
  URL of a batch was invalid at start. Single failed pages do not fail a job.
- **Expiry:** results live `Jobs:RetentionHours` (24) after the end; then pages and blobs are deleted in batches of 500.
  The `Job` document and its events stay; its detail page says that the content expired. `GET` on the compat facade
  answers 404 after expiry, as Firecrawl does.

## 3. Batch

`StartBatch` validates and normalizes every URL. Invalid ones fail the request with 400 unless `ignoreInvalidUrls`; then
they are returned in `invalidUrls`. Duplicates (same `UrlKey`) run once. No discovery, no path filters. 10,000 URLs at
most, inserted with Marten bulk insert in the start transaction.

## 4. Crawl

> **The code differs:** the public suffix list is a file in `Infrastructure/Urls/Suffixes`, without the package
> Nager.PublicSuffix.

| Option | Meaning |
|---|---|
| `limit` | pages dispatched at most, the start page included. Discovery stops inserting once `Discovered` reaches it. |
| `maxDepth` | link hops from the start URL. Start and sitemap URLs are depth 0. Pages at `maxDepth` are scraped, their links not followed. |
| `includePaths`, `excludePaths` | .NET regular expressions with `RegexOptions.NonBacktracking`, 250 ms, matched against the path, or the whole URL with `matchFullUrl`. Exclude wins. At most 100 each, 1,000 characters each. A pattern the engine refuses is `invalid_request` at start. |
| `entireDomain` | false: only URLs below the start URL's path. The parent of the start path is the folder: `/docs/intro` covers `/docs/`. |
| `subdomains` | hosts under the start URL's registrable domain (public suffix list, `Nager.PublicSuffix` or an embedded list; the builder checks the license) |
| `externalLinks` | other hosts at one hop; their links are not followed |
| `sitemap` | `include`: sitemap URLs join the frontier at start. `skip`. `only`: no link discovery. |
| `ignoreQueryParameters` | the key drops the whole query |
| `delayMs` | between two pages of the job; sets the window to 1 |

- **Link source:** links of the page's full DOM, never of the extracted main content, so `mainOnly` does not hide
  navigation. The scrape result carries `DiscoveredLinks` for this, whatever formats were asked for.
- **Skipped at discovery:** other schemes, `rel=nofollow` is followed (as Firecrawl does), known binary extensions other
  than documents, URLs over 2,048 characters, a path in which one segment repeats more than 4 times (crawler traps).
- **Robots:** a disallowed URL becomes `Skipped` with code `robots_denied` and shows under `robotsBlocked` in the compat
  errors. The start URL denied: the job fails with `robots_denied`.
- **Redirects:** the final URL's key is claimed as well. When another page already holds it, the page becomes `Skipped`
  (`duplicate`), so `/a` and `/b` that both lead to `/c` yield one document.
- **Canonical** links are reported, not used for deduplication.

## 5. URL normalization

`UrlNormalizer` (in `Infrastructure/Urls`), used by jobs, map and cache: lower-case scheme and host, punycode, default
port removed, dot segments resolved, percent-encoding normalized (unreserved decoded, hex upper-case), empty path is
`/`, fragment dropped except `#!` and `#/`, tracking parameters dropped (`utm_*`, `gclid`, `fbclid`, `msclkid`,
`mc_eid`), remaining parameters keep their order. `http` and `https`, `www.` and bare host, and a trailing slash count
as different URLs in the request but as **the same key** within one job and in map results.

## 6. Map

> **The code differs:** the map stands in `Features/Mapping`.

`SiteMapper`: sitemap discovery (`Sitemap:` lines of robots.txt, then `/sitemap.xml`, `/sitemap_index.xml`), plus the
links of the start page, plus URLs known from cached pages of the host when `useCache`. Steps run in parallel inside
the timeout; what arrived before it counts, with a warning.

- **Sitemaps:** XML index files (nested to depth 3, at most 200 files), url sets, gzip by magic bytes, plain text
  lists, RSS and Atom. XML readers prohibit DTDs. Each file at most 50 MB unpacked. Entries are kept 24 h in
  `SitemapEntry` (`ignoreCache` in compat turns that off).
- **Filter:** same host, with `includeSubdomains` the registrable domain.
- **`search`:** ranks, never drops: exact phrase in the title, then in the path, then token overlap in title,
  description and path; ties keep sitemap order. Titles exist only for links with anchor text or cached pages.
- **Limit** applies after ranking.

## 7. Page cache

`CachedPage { Id = CacheKey, Url, FinalUrl, StatusCode, ContentType, Rung, WaitedMs, Mobile, FetchedAt, ExpiresAt,
BodyBlob, Headers (a safe subset) }`. The cache holds the **fetched page**, not the formats, so a later request with
other formats or filters hits it too.

- **Key:** SHA-256 of normalized URL, `mobile`, `country`, `languages`.
- **Never read or written:** requests with custom headers, actions or `skipTlsVerification`.
- **Hit** when all hold: `FetchedAt >= now - maxAge`; the entry's rung satisfies the request (`waitForMs` above 0 or a
  wait selector needs a browser entry that waited at least as long; `browser.mode = always` needs a browser entry); no
  screenshot is asked for. A screenshot always fetches.
- **`maxAgeMs`:** 0 bypasses reading. Default 2 days; above 7 days it is capped at 7 (`Cache:MaxAgeDays`).
- **`minAgeMs`:** set means cache only: an entry at least that old and within `maxAge`, else `not_cached`.
- **Written** when `store`, the status is 200 to 299, and the page is not judged blocked or empty. Documents are
  cached as their original bytes up to 20 MB.
- **Expiry:** `Cache:RetentionDays` (7). `fetch.cache` says `hit`, `miss` or `bypass`.
- **Single flight:** identical requests in flight share one fetch (keyed by the cache key plus rung needs), so ten
  parallel callers do not hit a site ten times. One caller cancelling does not cancel the others.

## 8. Webhooks

> **The code differs:** events are rows (`WebhookDelivery`) with a sender of their own, not messages on a queue
> `webhooks` (D103).

- `JobWebhook` in the request. Events: `started`, `page`, `completed`, `failed`. Messages go through the outbox in the
  transaction of the change they tell about: `DeliverWebhook(JobId, Event, PageId?, DeliveryId)` on the durable queue
  `webhooks` (4 parallel).
- **Body, native job:** `{ id, type: "job.page", jobId, kind, page | job, metadata, createdAt }`. **Compat job:** `{
  success, type: "crawl.page" | "batch_scrape.completed" | …, id, webhookId, data, metadata, error? }`, where
  `success` is a boolean and `data` is always an array. A job remembers which facade started it.
- **Headers:** the caller's own, `Content-Type`, and `X-Crawlstone-Signature: sha256=<hex>`; a compat job also gets
  `X-Firecrawl-Signature` with the same value. HMAC-SHA256 of the raw body with `Webhooks:SigningSecret`, which is
  generated on first start and shown as set in the settings; rotating it there reveals the new value once.
- **Delivery:** 10 s timeout, no redirects, `AddressGuard` applies, http allowed only with `Webhooks:AllowHttp`
  (default true, since receivers sit in the same network; private addresses need an entry in
  `Fetching:AllowedPrivateHosts`). 2xx is success. Otherwise retries after 1, 5 and 15 minutes, then given up. Each
  attempt is a line in `WebhookDelivery`.
- **Order:** not guaranteed. `started` is sent before the first page is dispatched, `completed` after the last page's
  delivery is queued.

## 9. Edge cases

> **The code differs:** a page that was cut off runs again only without actions, and three times at most.

- Cancel while the last page completes: the lock decides; the later one is a no-op. Never two final events.
- A crawl whose limit is reached while pages are open: discovery stops, open pages finish.
- Two pages discover the same URL at the same time: the lock serializes, the unique index backs it.
- A process killed between fetch and completion: the page is fetched again. Accepted. The job goes on about 10 s after
  the kill in the same container, about 80 s in a new one.
- A page with 5,000 links: insert in one batch, cut at the limit.
- A job whose API key was revoked keeps running; the record keeps the key's name.
- `appendToId` of the compat batch: adds URLs under the lock while the job runs, 400 once it has ended.
- Time moves only through `TimeProvider`, sweeps included.

## 10. Tests

- **Engine** with a fake `IScraper` with gates: 500 pages at window 20 finish exactly once; duplicate message; cancel
  mid-flight; crash simulation (a page left `Dispatched`, then the sweep); limit under parallel discovery.
- **Crawl** against the test site (`70-testing.md` §3): depth, include and exclude, subdomains, external hop, sitemap
  modes, robots, redirects, query handling, traps.
- **Cache:** one test per rule of §7, on `FakeTimeProvider`.
- **Webhooks:** a receiver on the test site; signature, retry schedule, private address refused, body per facade.
- **Compat:** SDK `CrawlAsync` with `next` paging over 250 pages.

## 11. Acceptance checks

1. A crawl of the 300-page test site ends `completed` with `total = completed + failed` and one `JobCompleted` event,
   20 runs in a row.
2. Cancel answers in under a second while pages are being fetched, and no page of that job is fetched 5 s later.
3. The host is stopped mid-crawl and started again; the crawl finishes.
