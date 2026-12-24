# 00 CTO plan

The plan of record for Crawlstone v1. `docs/request.md` (the owner's brief) wins over it; `ledger/decisions.md` records
every deviation and wins over the plan where newer. Lead-dev plans 10 to 80 hold the contracts builders follow. Research
with sources sits in `docs/plan/research/` (`firecrawl.md`, `stack.md`, `engine.md`); a plan cites it as R-fc, R-stack
and R-engine. Decisions of this plan carry an id, P1 to P20 (§10).

## 1. Goals

1. A scrape, search, crawl, map and batch API that turns public web pages into LLM-ready content.
2. Outreach switches from Firecrawl by changing only base URL and key.
3. One container an internal team can run: web host, Postgres, SearXNG. Nothing else is required.
4. Every request explains itself: which rung served it, from which cache state, how long, and why it failed.
5. Tunable at runtime from a dashboard that people enjoy using.

## 2. Non-goals

- CAPTCHA solving, fingerprint spoofing, logged-in browsing of third-party accounts.
- Multi-tenancy, credits, billing. Change monitors, Agent, Interact, browser sandbox (`99-roadmap.md`).
- Horizontal scaling. v1 runs as **one instance** (P1). Nothing blocks a second one later; `99-roadmap.md` lists what
  would have to move out of process.

## 3. Architecture

> **The code differs:** The host is built; `docs/bootstrap.md` no longer describes a skeleton. The map has a feature
> of its own, `Features/Mapping`.

One web host, `src/Crawlstone` (.NET 11, C# 14), with vertical slices in `Features/<Feature>/`, each registered by its
own `Add<Feature>()`. Tests in `src/Crawlstone.Tests`. The skeleton exists: `docs/bootstrap.md` says what, and the
repository's `CLAUDE.md` holds the house rules. Where a name in this plan differs from the skeleton's, the skeleton
wins.

```
 API caller ──► /v2/* compat facade ─┐                          ┌─► Http rung ─────────────► direct or proxy
                                     ├─► Scraping ─► Fetching ──┤
 API caller ──► /api/v1/* native ────┤      │                   └─► Browser rung ─► Egress gateway ─► direct or proxy
                                     │      └──► Content ─► markdown, html, links, metadata, documents, LLM JSON
 Dashboard ──► Blazor pages ─────────┤
                                     ├─► Searching ─► SearXNG | Brave | Serper ─► Scraping (optional)
                                     └─► Jobs (crawl, batch) ─► durable Wolverine queue ─► Scraping
                                                          Postgres: Marten documents, events, blobs, Wolverine inbox
```

| Feature | Folder | Owns |
|---|---|---|
| Settings | `Features/Settings` | runtime settings: options overlay, events, metadata |
| Audit | `Features/Audit` | audit entries projected from events |
| ApiKeys | `Features/ApiKeys` | issue, rotate, revoke, the API key scheme, rate limits |
| Fetching | `Features/Fetching` | rungs, ladder, egress gateway, address guard, politeness, robots, browser pool |
| Proxies | `Features/Proxies` | proxy pool, stickiness, health |
| Content | `Features/Content` | decode, clean, main content, markdown, metadata, links, documents |
| Extraction | `Features/Extraction` | LLM JSON and summary |
| Scraping | `Features/Scraping` | the scrape pipeline, native scrape endpoint, page cache |
| Searching | `Features/Searching` | providers, native search endpoint |
| Jobs | `Features/Jobs` | crawl and batch jobs, the page queue, map, webhooks |
| Compat | `Features/Compat` | Firecrawl v2 shapes and routes. Maps, never decides. |
| Activity | `Features/Activity` | request log, retention |
| Ui, Shell | `src/Crawlstone.Ui`, `Components/Shell` | design system, layout, navigation, theme (from bootstrap) |

**Dependencies point one way:** Compat → (Scraping, Searching, Jobs) → (Fetching, Content, Extraction) → (Proxies,
Settings). A lower feature never names a higher one. A convention test holds this.

**Calls.** Synchronous work (scrape, search, map) runs through services (`Scraper`, `Searcher`, `SiteMapper`), called by
both APIs, the playground and the job worker, because a request waits for them and a durable queue adds nothing (P2).
State changes (keys, settings, proxies, jobs) run as Wolverine commands with the Marten outbox. Native endpoints are
Wolverine.HTTP. Compat endpoints are minimal API endpoints with their own JSON reader, because every error, malformed
JSON included, must have Firecrawl's body (P3).

## 4. Data

Marten 9 with Guid streams (v7 ids from `TimeProvider`), quick append, event metadata with user name (the actor).

| Data | Kind | Why |
|---|---|---|
| Job lifecycle (`JobStarted`, `JobCompleted`, `JobFailed`, `JobCancelled`) | event stream, inline projection `Job` | history matters; at most a handful of events per job |
| API key (`ApiKeyIssued`, `ApiKeyRenamed`, `ApiKeyLimitChanged`, `ApiKeyRotated`, `ApiKeyRevoked`) | event stream, inline `ApiKey` | who changed access, when |
| Settings (`SettingChanged`, `SettingReset`) | one fixed stream, inline `SettingOverrides` | every change is audited |
| Proxy (`ProxyAdded`, `ProxyChanged`, `ProxyEnabled`, `ProxyDisabled`, `ProxyRemoved`) | event stream, inline `ProxyEndpoint` | the same |
| `AuditEntry` | document, inline projection over the audited events | keyset paging and filters without reading the event table |
| `JobPage` (one URL of a job), `JobProgress` (counters) | documents | thousands per job, updated often; per-page events would only make contention (P4) |
| `RequestRecord` (request log) | document, retention 30 days | high volume, no history worth keeping |
| `CachedPage`, `RobotsEntry`, `SitemapEntry`, `HostProfile`, `ProxyHealth`, `ApiKeyUsage` | documents | disposable state |
| `WebhookDelivery` | document | delivery log of a job |
| Page bodies, job results, screenshots, PDFs | table `crawlstone_blobs` (bytea, brotli where textual, `expires_at`) | binary content in jsonb bloats by a third and rewrites on every update (P5) |
| Data Protection keys | documents through an `IXmlRepository` | one backup holds the keys and what they protect |

Secrets never enter an event in clear. `SettingChanged` and proxy events hold Data Protection ciphertext and the audit
sentence says only that the secret changed.

Schema: applied on startup in every environment, as bootstrap set it up. No switch in v1.

## 5. The fetch ladder

| Rung | What | Entered when |
|---|---|---|
| `Http` | `SocketsHttpHandler`, HTTP/2, realistic headers, gzip, br, zstd | default start |
| `Browser` | headless Chrome through Playwright, one context per request | the request needs a browser (actions, screenshot, wait, mobile viewport), or the HTTP result looks blocked, empty or like a challenge page |
| `ProxyHttp` | the HTTP rung through a proxy of the pool | a document or a non-HTML resource was blocked or unreachable directly |
| `ProxyBrowser` | the browser through a proxy | the browser result is still blocked, or the site was unreachable directly |

Proxy rungs exist only while the pool holds an enabled, healthy proxy. The ladder never repeats a rung for one
request, stays inside the request's timeout, and returns the **best** result: when every rung is blocked, the caller
gets the last page with its status code, or an error when no rung produced a page. A `HostProfile` remembers for 24 h
which rung a host needed, so the next request starts there. Every attempt is recorded. Details: `20-fetch-engine.md`.

## 6. APIs

- **Native**, `/api/v1`: resource style, camelCase, RFC 9457 problem details with a stable `code`.
  `10-api-and-compat.md` §2.
- **Compat**, `/v2`: the paths and shapes the .NET `firecrawl-sdk` uses. Verified: it calls only v2 in every release
  (1.0.0 to 1.17.0), so v1 is not built (P6). The facade maps a request onto the native request record, calls the same
  service and maps the result back. It holds no logic of its own beyond defaults and shapes.
- **Files**, `/files/{token}`: screenshots and PDFs by an unguessable token until they expire. No key needed, as
  clients hand these links on.
- **OpenAPI** at `/openapi/v1.json` for the native API.

## 7. Security

- **Server-side requests are the main risk.** Every outgoing connection of the engine, webhooks included, passes the
  `AddressGuard`: DNS is resolved once, private, loopback, link-local, multicast, unique-local, CGNAT, metadata and
  mapped addresses are refused, and the connection goes to the address that was checked. Redirects are followed by hand
  and checked again. Chrome has no direct network path: it talks only to Crawlstone's in-process **egress gateway**,
  which applies the same guard to every subresource, redirect and WebSocket (P7).
- **API keys.** `crawlstone_` + 43 base62 characters (32 random bytes) + 6 characters checksum. Stored: SHA-256, the
  last four characters, name. Shown once. Rotation keeps the old key valid for 24 h by default. The compat facade takes
  the same key as `Authorization: Bearer`; the native API also takes `X-Api-Key`.
- **Dashboard.** OIDC code flow with PKCE against Authentik, HttpOnly cookie. Access needs the group named in
  `Crawlstone:Authentik:RequiredGroup` (default `crawlstone-admins`); a user without it sees the no-permission page. The
  circuit re-checks the session's end every 5 minutes. One role in v1: whoever has access may do everything (P8).
- **Scheme separation.** API policies name the key scheme, dashboard policies the cookie scheme. Neither accepts the
  other. Cookie-signed mutations need antiforgery.
- **Secrets** (proxy passwords, search and LLM keys, webhook secret) are encrypted with Data Protection, keys in
  Postgres, themselves encrypted with a certificate that is required outside Development. The dashboard never shows
  one again, only that it is set.
- **Untrusted content.** Page text is data. The extraction prompt says so and gives the model no tools. HTML shown in
  the dashboard renders as text or in a sandboxed frame without scripts.
- **Limits** on body size (50 MB), decompressed size, redirects (10), pages per document, actions (50), URLs per batch
  (10,000), regex time (250 ms), queued requests.
- **Logs and traces** drop query strings of scraped URLs, headers and bodies. The request log keeps the full URL, since
  the owner needs it, and expires.

## 8. Configuration

Standard .NET options with one extra configuration source (P9):

```
appsettings.json  <  environment (__) and .env  <  dashboard overrides (Marten)
```

- **Bootstrap settings** (connection string, Authentik, data protection, OTLP, public URL) are read at startup and are
  not editable in the dashboard.
- **Runtime settings** are options classes marked `[RuntimeSettings]`. A configuration provider backed by the settings
  stream overlays them, so consumers just use `IOptionsMonitor<T>`. The settings page is generated from the metadata of
  the same classes: label, help, unit, range, secret. A new setting is one property (`80-ops.md` §3).

## 9. Observability

OpenTelemetry traces, metrics and logs over OTLP when `OTEL_EXPORTER_OTLP_ENDPOINT` is set. A feature's
`ActivitySource` and `Meter` are named `Crawlstone.<Feature>`. Spans per scrape, rung, extraction, search and job page.
Metrics: requests by outcome and rung, ladder escalations by reason, browser pages in use, queue depth, cache hits,
proxy health. `/health/live` and `/health/ready` (Postgres). Details: `80-ops.md` §5.

## 10. Risky decisions, decided

| Id | Decision | Alternatives that lost |
|---|---|---|
| P1 | One instance. Host limits, browser pool and rate limits live in process; Wolverine runs in `Solo` mode. | Distributed locks and limiters: cost on every fetch for a load one host carries. |
| P2 | Synchronous work runs in services, not through the bus. | `InvokeAsync` for scrapes: a second timeout, no durability gained. |
| P3 | Compat routes are minimal API with an own JSON reader and error filter. | Wolverine.HTTP: it writes problem details itself for malformed JSON. |
| P4 | Crawl frontier in documents under a job lock; events only for the lifecycle; durable Wolverine messages carry one page each. | Saga or per-page events: raced appends and dead letters at 10,000 pages. |
| P5 | Large bodies in one `bytea` table with expiry, behind `IBlobStore`. | jsonb, or S3: another service to run. |
| P6 | Compat covers v2 only. | v1: no SDK version calls it. |
| P7 | An in-process egress gateway is Chrome's only way out. It also authenticates to upstream proxies. | Route interception: misses WebSockets and leaves DNS rebinding open. |
| P8 | One dashboard role. | Permission catalog: no second kind of user exists. |
| P9 | Settings are an `IConfiguration` overlay. | Own settings store and lookup API: hand-built plumbing per setting. |
| P10 | Playwright for .NET. | PuppeteerSharp sees redirects but has weaker actions and left Chrome running; raw CDP means rebuilding both. The gateway closes Playwright's gap. |
| P11 | Blocked pages return the page with its real status, not an error. `metadata.statusCode` tells. | Failing: Firecrawl clients expect 200 with the target's status. |
| P12 | Main content is picked by rule from three candidates, not by Readability alone. | Readability alone drops tables, code and landing pages. |
| P13 | Runtime-schema JSON extraction uses `IChatClient` directly with a JSON schema response format. Typeshift stays the library for agents with tools; its response format is fixed in code. | A Typeshift agent per schema: not possible at run time. |
| P14 | The versions bootstrap pinned stay: Marten 9.64, Wolverine 6.68, Alba 8.5, xUnit v3 4.0, FluentAssertions 7.2. Marten and Wolverine docs online describe the next majors, so check members against the package. | Newer majors: the brief fixes them. |
| P15 | robots.txt applies to every page a caller asks for, single scrapes included, while the toggle is on. | Only for crawls: contradicts the brief. An owner call for Outreach (`ledger/owner-calls.md`). |
| P16 | Job creation is idempotent: `x-idempotency-key`, and for the compat facade an identical start by the same key within 10 s returns the existing job. The SDK retries a POST after a 5xx or a dropped connection. | Nothing: duplicate crawls. |
| P17 | Bursts wait, they are not rejected: requests queue inside their timeout and only a full queue answers 429. The SDK does not retry 429. | A hard concurrency limit. |
| P18 | The dashboard is Blazor interactive server without prerendering, own components ported from Outreach. | WebAssembly: a second project and an API for every page. |
| P19 | Extract (`/v2/extract`) is not built. Firecrawl's docs say its cloud removed it on 2026-12-17, and no SDK version has a method for it. The `json` format covers the need. | A deprecated async endpoint. |
| P20 | Chrome for Testing from `CHROME_PATH` everywhere: dev, tests and the image, which pins the same version. Playwright downloads no browser. | Playwright's own browsers: a second version and a larger image. |

## 11. Risks

| Risk | Mitigation |
|---|---|
| Sites block a datacenter address | proxies as rungs, health per proxy and host, honest status in the response |
| Chrome leaks memory or hangs | one context per request, hard deadline, recycle after 100 pages or 30 minutes, kill the process on timeout, `/dev/shm` sized in compose |
| Markdown quality is subjective | a golden corpus of page snapshots with reviewed expected output; a change shows as a diff |
| Main content dropped | the rule in `30-content.md` §4 falls back to the cleaned body; the corpus holds landing pages, docs, shops and forums |
| SearXNG engines block a datacenter address | several engines, provider fallback, Brave and Serper adapters ready for a key |
| Contract drift with the SDK | contract tests with the real package, oldest and newest release |
| A job never finishes | state transitions under one lock, durable messages, a sweep that re-dispatches |
| Postgres grows without bound | every disposable row has an expiry; one hourly retention sweep |
| Regular expressions from callers | non-backtracking engine, 250 ms limit |
| Builders invent abstractions | contracts named here, reviews against them |

## 12. Milestones

| M | Name | Demonstrates | Plans |
|---|---|---|---|
| M0 | Foundation | settings, keys, audit, blobs, shell and components | 10 §4, 60 §2, 80 |
| M1 | Scrape | HTTP, browser, proxy, content, cache, native and compat scrape with the real SDK; actions, screenshots, documents and LLM JSON | 10, 20, 30 |
| M2 | Search | SearXNG, Brave, Serper, search with scraping | 50 |
| M3 | Jobs | batch, crawl, map, webhooks | 40 |
| M4 | Dashboard | activity, requests, keys, playground, jobs, proxies, settings, audit | 60 |
| M5 | Ship | container, compose, telemetry, live smoke, handover | 80 |

Priority order is the brief's: scrape, search, then the rest. Dashboard pages of a feature may land as soon as its
backend has.

## 13. Definition of done

All of these hold, each with evidence in `docs/plan/HANDOVER.md`:

1. Every v1 item of `docs/request.md` §2 works through the native API and, where Firecrawl v2 has it, through the
   facade.
2. The contract tests pass with `firecrawl-sdk` 1.0.0 and the latest release, `next` paging included.
3. `dotnet build -warnaserror` is clean, the full suite is green twice on one commit, the second
   time with the network cut (`tools/qa/offline-suite.sh`),
   `dotnet format --verify-no-changes` passes.
4. Every dashboard page of `60-dashboard.md` has passed the UX QA, with screenshots under `docs/qa/`.
5. The security tests of `70-testing.md` §6 pass: no private address is reachable over any rung, redirect or webhook.
6. `docker compose up` in a clean checkout serves the dashboard, scrapes a JS page and searches through SearXNG.
7. The live smoke ran against real public sites and its report names what failed and why.
8. Every review finding is fixed or has a ruling. Every owner call is listed with its default.
9. `docs/plan/HANDOVER.md` holds the release checklist and the steps to point Outreach at Crawlstone.
