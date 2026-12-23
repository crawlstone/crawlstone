# 70 Testing

How every slice proves itself. The skills `csharp-test-formatting`, `event-sourced-dotnet-integration-tests`,
`blazor-bunit-page-tests` and `test-data-catalog` hold in full; this plan adds what is special about Crawlstone.

## 1. Layers

| Layer | For | Runs |
|---|---|---|
| Unit | pure logic: ladder planner, block detector, robots, normalizer, converters, mapping | always |
| Integration (Alba, Testcontainers Postgres) | every endpoint, command, projection, job flow | always |
| Browser | the browser rung, gateway, actions, screenshots, against real Chrome | always; needs `CHROME_PATH` |
| Page (bUnit) | every dashboard page and state | always |
| Contract | compat endpoints driven by the real `firecrawl-sdk` | always |
| Proxy | rungs through a real proxy container, `gogost/gost:3.3.3` (HTTP and SOCKS5 with a password, one log line per connection) | always; Docker is there anyway |
| `Live` | public sites, SearXNG container | only when named: trait `Category=Live`, skipped unless `CRAWLSTONE_LIVE=1` |

No test of the plain run reaches the internet. A guard in the fixture enforces it: the test host's resolver knows only
the test site's names and fails every other lookup.

## 2. Host fixture

Built on `Testing/Fixtures/{PostgresServer,FixtureBase,AppFixture}` from bootstrap: one Postgres container per run, one
database and one Alba host per fixture, a collection per slice.

- `FakeTimeProvider` registered in place of `TimeProvider.System`, advanced by tests. Browser and network timeouts run
  on real time, since Chrome does.
- Replaced services: `IHostResolver` (names of the test site to loopback), `IChatClientFactory` (scripted client),
  search base addresses (test site), OIDC (Alba's stub for the cookie scheme only, so API key tests run the real
  handler).
- One shared `BrowserPool` per run as an assembly fixture, because a Chrome start costs a second or more.

## 3. The test site

`Testing/Site/TestSite.cs`: a second Kestrel host inside the test process on a free loopback port, answering for
made-up hosts (`shop.test`, `docs.test`, `other.test`, `sub.docs.test`) by `Host` header. `IHostResolver` maps them to
loopback, and `Fetching:AllowedPrivateHosts` lists them, so the address guard stays on in tests. HTTPS uses a
throwaway certificate; one host has an invalid one for `skipTlsVerification`.

| Area | Pages |
|---|---|
| Content | article, docs page with code and tables, landing page, product page, forum thread, page without `<main>`, right-to-left page, legacy charsets (windows-1252, Shift_JIS, no declaration) |
| JavaScript | client-rendered shell that fills after 300 ms, content after a click, infinite scroll, a page that never goes idle, one that opens a dialog, one that crashes the tab |
| Blocking | 403 with a challenge look-alike, 429 with `Retry-After`, a page that is fine only in a browser, one that is fine only through the proxy (checks a header the proxy adds) |
| Network | redirect chain, loop, redirect to a private address, slow headers, slow body, endless body, wrong length, gzip bomb, brotli, zstd, 204, empty 200 |
| Documents | PDF (text, two columns, scanned, encrypted), DOCX, a PDF served as `application/octet-stream` |
| Crawl | `docs.test` with 300 generated pages, robots.txt, a nested gzipped sitemap index, a calendar trap, duplicates by query, external links |
| Services | recorded SearXNG, Brave and Serper answers, a webhook receiver that records and can fail n times |

`Site.Requests` records every request (host, path, headers, time), so tests assert what was fetched, how often and how
far apart. All fixture pages are written for this project. No copied third-party content.

## 4. Naming and shape

Folders mirror production: `src/Crawlstone.Tests/Features/<Feature>/`. Shared parts in
`Testing/{Bases,Fixtures,Data,Assertions,Site}`. Names `Given_<state>_<outcome>`. Theories for tables such as the
error catalog, the ladder and private address ranges.

**Golden corpus** for markdown: `Testing/Corpus/<case>/{input.html,expected.md,options.json}`. The test compares and
writes `actual.md` beside it on a difference (ignored by Git). Expected files change only in a commit that says why.

## 5. Contract tests with the real SDK

- `Crawlstone.Tests` references the latest `firecrawl-sdk`. A sibling project `src/Crawlstone.Tests.SdkFloor` references
  release 1.0.0 and compiles the **same linked test files** (`src/Crawlstone.Tests/Contract/*.cs`), since one project
  cannot hold two versions of a package. Both pin exact versions. The release Outreach uses is not visible from here
  (its old repository is off limits), so floor and latest bracket it; the owner can add it with one line
  (`ledger/owner-calls.md`).
- The client gets the Alba host's `HttpClient` and `apiUrl` `http://localhost`.
- Covered: scrape with every supported format, options that change the request, search with and without scraping, map
  on both releases, crawl with `next` over 250 pages, batch with invalid URLs, cancel, errors, credit usage,
  concurrency, and each error path (401, 400, 404, 429, 408) with the exception type the SDK throws.

## 6. Security tests

One class per surface, each a theory over the same address list (`127.0.0.1`, `[::1]`, `10/8`, `172.16/12`,
`192.168/16`, `169.254.169.254`, `100.64/10`, `0.0.0.0`, `[::ffff:127.0.0.1]`, `fd00::/8`, `fe80::/10`, decimal and
octal spellings, a name that resolves to one, a name whose second lookup does):

1. HTTP rung, direct and after a redirect.
2. Browser: navigation, redirect, image, fetch, WebSocket, iframe, `file:`, `chrome:` and `view-source:` URLs.
3. Sitemaps, robots.txt, webhooks, proxy test.
4. Files route: wrong token, expired token, path tricks, content type and `nosniff` of what it serves.
5. Schemes: key on dashboard routes, cookie on API routes, revoked and expired keys, missing antiforgery.
6. Logs: a secret in a URL query, header or setting never appears in the log recorder.

## 7. Convention tests

Feature dependency direction (`00-cto-plan.md` §3), every endpoint has an auth policy or is on the short anonymous
list, every event type is audited or listed as not audited, every `[RuntimeSettings]` property has label and help, no
raw colors outside `tokens.css`, `BannedSymbols` (clock, `Guid.NewGuid`), test naming.

## 8. Flakes

A flaky test is a defect with a cause. Wait on a condition (row state, DOM, recorded request), never on time. The last
slice of each milestone runs the suite twice, once with the network cut (§10.1).

## 9. Speed

The plain run takes 10 to 17 minutes on 4 cores (owner call 50) and 4.5 GB at its peak. Browser tests share one Chrome and run in one collection. Two builders
never run the full suite at once (`flock -o /tmp/crawlstone-suite.lock`).

## 10. Acceptance checks

1. The plain run passes with outbound network cut off.
2. Breaking a rule on purpose (a guard bypass, a renamed compat field) fails a test. Each reviewer names one such probe.
