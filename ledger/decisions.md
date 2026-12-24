# Decisions

Newest section last. Plan decisions P1 to P20 are in `docs/plan/00-cto-plan.md` §10. Rulings on reviews get a section
per slice, precise enough for a builder that never saw the review: accepted with fix, test and the slice that takes
it, or rejected with the reason.

## Setup (2026-12-21)

- **D1. Agent names carry the prefix `crawlstone-`** (files `builder.md`, `reviewer.md`, `ux-reviewer.md`,
  `sweeper.md`). Sessions hold several repositories side by side, and Typeshift and Outreach define a `builder`,
  `reviewer` and `ux-reviewer` of their own.
- **D2. The ledger is committed** and visible on GitHub, as the owner asked. Builders commit their report with their
  slice.
- **D3. SDK releases in the contract tests: 1.0.0 and the latest.** The release Outreach uses stands only in its old
  repository, which is off limits. Owner call 6.
- **D4. Compat covers v2 only,** since no `firecrawl-sdk` release calls v1 (run against a local listener,
  research/firecrawl.md).
- **D5. Alba stays at 8.5** as bootstrap pinned it and the brief names it.
- **D6. robots.txt that answers 5xx or cannot be read blocks the fetch,** as RFC 9309 demands. The toggle is the way
  out.
- **D7. The map feature gets a folder of its own,** `Features/Mapping`, so it can be built beside jobs. The plan's §3
  lists it under Jobs. `UrlNormalizer` sits in Infrastructure, which both use.
- **D8. The required group stays `crawlstone-admins`,** bootstrap's default.
- **D9. The dashboard has no own sign-in page.** A page request goes straight to Authentik; the access documents get
  the UX QA.

## S01 hand-back (2026-12-21)

- **D10. The contracts S01 chose stand,** where they differ from the plan: `CrawlstoneError.RetryAfter` and
  `.NotConfigured`; browser, request and action records in Fetching, content options in Content; `/v2`, `/files` and
  `/openapi` are API paths. `ledger/reports/S01.md` lists them.
- **D11. S06 maps OpenAPI** (`AddOpenApi`, `MapOpenApi`), S28 writes the layering convention test of 00 §3.
- **D12. A file token is a capability,** so it must not reach logs or telemetry: S06 redacts `/files/{token}` and never
  stores it in the request log; S27 checks the exported spans.
- **D13. `/files` holds a database connection while a slow client reads.** S27 bounds it: read the blob in chunks with
  a connection per chunk, or a deadline on the response.
- **D14. No axe package** (MPL-2.0 for its script). The UX reviewer checks contrast, names and focus by hand.
- **D15. Commit trailers:** a worker uses the attribution its own session's reminder prescribes, not the
  orchestrator's.

## Review of S01 (2026-12-21)

All six accepted. The fix slice F1 takes R1-3 to R1-6.

- **R1-1 → S06.** `ScrapeRequest` bound to `{"url": ...}` leaves the options null, and a misspelled member is ignored. Give it
  the defaults of `ScrapeOptions` and refuse unknown members. Tests: only `url`; `"fromats"` answers 400.
- **R1-2 → S08.** `/v2` errors that no endpoint wrote (401, 404, 405, 413, `CrawlstoneException`) must have the compat shape. S08
  adds a path-aware error writer and owns `src/Crawlstone/Infrastructure/{Errors,Http}/` for it. Test: one per status.
- **R1-3.** `ILiveFeed.Subscribe` takes `Func<LiveUpdate, Task>`; the feed observes the task and logs a failure. An async lambda
  is `async void` today, and a throw on a dead circuit can end the process. Tests: a handler that throws after an await.
- **R1-4.** `SamePageKey` keeps user info and trims one slash only: `https://alice@h/x`, `https://h/x` and `/a//`, `/a`
  are different pages. Tests in `Given_Another_Page_The_Key_Differs`.
- **R1-5.** 403 of a signed-in non-member and 405 carry a `code`: `forbidden` and `method_not_allowed`, added to the catalog.
- **R1-6.** The problem body carries `requestId` whatever the `Accept` header says. Test: `Accept: text/plain`.

## S02 hand-back (2026-12-21)

- **D16. Runtime settings as S02 built them replace P9 and 80 §3.1:** `[RuntimeSettings("Section")]` on the options class,
  `[Setting]` on the property, no registration, read through `IOptionsMonitor<T>`. The overlay is applied where options are
  built, not as an `IConfiguration` source, whose debug view prints secrets. Changes go through the `RuntimeSettings`
  service, never a Wolverine message, which would store a secret in clear. `ledger/reports/S02.md` says how to use it.
- **D17. Every feature that owns a section of 80 §3.3 marks its options class so,** in its own slice: Fetching S07
  (S03's class), Proxies S10, Content S05, ApiKeys S04, Scraping S06, Search S14, LLM S13, Jobs S16, Webhooks S19.
- **D18. S04, S10, S16 register an `IAuditSource`** for their events. A test fails otherwise.
- **D19 → F1.** `BlobStore` queues `select 1`, whose row Marten can read as another operation's result: use a command
  without rows. Test: a blob saved with a document that has a `Version` member, in one session.
- **D20 → S28.** Event timestamps use the system clock, since `StoreOptions.Events.TimeProvider` is not set. S28 decides after
  looking at what the async daemon does with it.
- **D21.** Every commit has to build and pass alone; four of S02 miss the column check. Not rewritten; later briefs repeat it.

## Review of S02 (2026-12-21)

All accepted, for F1, except the last.

- **R2-1.** Test that a change between `LISTEN` and the first load is not missed: commit a change in the first callback, await a
  second one. The two tests at `StoredSettingsTests.cs:77,89` pass with the order reversed.
- **R2-2.** `ConcurrentChangeTests.cs:47` also reloads and asserts both values on both instances.
- **R2-3.** `RuntimeSection.cs:159`: rules of a nested options class (`IValidatableObject`, class-level) run too. Test with a
  nested sample.
- **R2-4.** A `[Setting]` without a setter fails at startup with a clear message (`SettingDefinition.cs:35`).
- **R2-5.** The listening connection notices a silent death: a keepalive, or a wait with a timeout and a `select 1`. Test: kill the
  backend, change a setting, see it arrive (the reconnect has no test at all yet).
- **R2-6.** `RuntimeSettings.cs:56,60`: dispose the session, and with it the lock, before the reload and its listeners run.
- **R2-7 → S23.** `AuditLog.ListAsync` caps `count`; test a filter time with an offset other than UTC.

## S04 hand-back (2026-12-21)

- **D22 → F1.** The scheme `Bearer` is read in any casing, as RFC 9110 demands. This replaces 10 §6, first row, for casing;
  spaces and foreign keys stay a 401.
- **D23 → F1.** CLAUDE.md, House idioms, Endpoints: an API path needs `[Authorize(Policies.Api)]` or `[AllowAnonymous]`, other
  routes default to a signed-in member.
- **D24.** Limits count per instance (P1), no key cache, no scopes, only `Retry-After`: confirmed. S28 decides whether requests
  without a valid key need a limit per address.

## Review of S04 (2026-12-21)

All accepted, for F1.

- **R4-1.** `ScrapeSlots.cs:39`: one gate whose limits change in place. Today a changed setting makes a new, empty limiter, so old
  scrapes plus the new limit run and newcomers overtake the queue. Test: lower and raise both settings with a full queue.
- **R4-2.** `ApiKeysAuditSource.cs:29`: the note names the key as it was at the event's version. Test: rotate, then rename.
- **R4-3.** `SchemeSeparationTests.cs:105`: use `/api-keys`, a real page.
- **R4-4.** Assert that `ApiKey.CreatedAt` and `.RevokedAt` are filled by the inline projection; fix them if they are
  not.

## S03 hand-back (2026-12-21)

- **D25 → S07.** When the host itself cannot be reached (DNS, connect, TLS) while robots.txt is read, the answer is that error, not
  `robots_denied`: the caller should learn that the site is down. An answer of 5xx or 429 stays `robots_denied` (D6).
- **D26 → S07.** On a redirect to another origin every header the caller set is dropped, except `Accept`, `Accept-Language` and
  `User-Agent`. A key in `X-Api-Key` would otherwise reach a stranger.
- **D27.** 6to4 refused whole, robots.txt outside the host gate, no trace header to sites, own scanner in the page
  judge: confirmed. `NO_PROXY` is ignored: S27 documents it.
- **D28 → S27.** The retention sweep deletes expired `RobotsEntry` and host profiles.

## Review of S03 (2026-12-21)

All accepted, for S07, before its own work. Paths under `Features/Fetching/`.

- **R3-1, high.** `Judging/HtmlScanner.cs`: `<[^>]*>` is quadratic on a `<noscript>` with megabytes of `<`, synchronous, so no
  deadline stops it. Use `<[^<>]*>` and check every other pattern there for the same. Test: 5 MB of unclosed `<` judged in well
  under a second. **For all slices:** work on page text is linear in its size, proven by such a test.
- **R3-2.** `Robots/RobotsPolicy.cs`: the `#unverified` mark applies whenever `SkipTls` is on, http origins included.
- **R3-3.** `Http/RedirectFollower.cs`: a meta refresh to something other than http or https is ignored, the page is the result.
- **R3-4.** `Addresses/AddressGuard.cs`: a name DNS refuses to look up (`ArgumentException`, over 255 characters) counts as not found.
- **R3-5.** `HostGate` trims a trailing dot, so `shop.com.` shares the slots of `shop.com`.
- **R3-6.** The parsed robots file is cached in memory until it expires, bounded in number.
- **R3-7.** The guard also refuses the addresses of the machine's own interfaces, and those in a new list setting
  `Fetching:RefusedAddresses` (addresses or CIDR), where the operator enters the server's public address. Goes on the release checklist.
- Also: a test that a robots.txt that redirects to a private address ends in a refusal.

## S05 hand-back (2026-12-21)

- **D29.** `<br>` stays a plain newline: readers of this markdown are mostly language models, and a trailing backslash is noise.
- **D30.** Own linear selector matcher, `:has()` refused, panels of tabs and accordions kept: confirmed.
- **D31 → S29.** Read the markdown of 15 real pages next to the page; until then quality on real pages is unproven.
- **D32 → S28.** The hostile-input tests cost 40 s of CPU and read the real clock: bound them by counted work or smaller input.

## Review of S05 (2026-12-21)

All accepted, for fix slice F2 (escalated: strong, high). Paths under `Features/Content/`. Reproduce each one first: the costs were
read from the code, not measured.

- **Shape of the fix:** one budget per document, checked in one place, instead of a patch per loop: a cap on **all** nodes (text and
  comments count, 250,000), on resolved URL length and their total, on table cells after padding, and on what is written. Over a cap
  the part is left out with a warning, or the page answers `unprocessable`, never a crash. Every remaining loop is linear and
  checks the token.
- **R5-1, high.** `Dom/UrlResolver.cs:13`: a `<base>` of 60 KB times 300,000 links is 18 GB.
- **R5-2, high; R5-7.** `Markdown/TableGrid.cs:45,56,71`: padding a ragged table, and cloning a cell with a large rowspan and much
  markup, go past `MaxCells`.
- **R5-3, high.** `Cleaning/Comments.cs:19`: a million comments, removed from the back with a search from the front.
- **R5-4, high.** `Cleaning/PageCleaner.cs:30`, `Dom/DomExtensions.cs:40,53`, `Markdown/CellFlattening.cs:33`: siblings removed or moved
  one by one.
- **R5-5, high.** `Cleaning/CodeText.cs:56`, `Markdown/InlinePreparation.cs:49`, `CellFlattening.cs:18`: next or previous sibling per
  element.
- **R5-6.** `Cleaning/Images.cs:45`, `Cleaning/CodeLanguage.cs:34,58`: work repeated per image and per `<pre>`.
- **R5-8.** `Cleaning/SelectorFilter.cs:29`: a match inside another match, at any depth, is not taken out again.
- **R5-9.** `Decoding/TextDecoder.cs:74`: `charset=utf-7` counts as an unknown name.
- **R5-10.** `MainContent/MainContentExtractor.cs:20`: `Html` holds a `<body>`; move the child nodes. Test on `Html`.
- **R5-11.** `ContentReader.cs:25`: the limit starts when the work starts; waiting uses the caller's token.
- **R5-12, with D32.** `HostileInputTests` assert how the work grows (n against 4n, counted), at the real limits, with the cases above.
- **R5-13, new.** An image with an empty `alt` and no caption is decoration: left out of the markdown, kept in `Images`.

## F1 hand-back (2026-12-21)

- **D33.** `forbidden` (403) and `method_not_allowed` (405) join the catalog of 10 §1.1.
- **D34 → S08.** A compat problem writer is registered before `AddProblemDetails`, or it is not asked.

## Review of F1 (2026-12-21)

No defect in the product code; three tests that pass without what they protect. All accepted, F2 takes them last.

- **RF1-1.** `StoredSettingsTests.cs:123`: pass a heartbeat of an hour, or the 30 s one delivers the second call.
- **RF1-2.** The heartbeat of `SettingsWatcher.cs:15` is settable per host, and `SettingsFixture` sets it far off: today it hides a
  lost `NOTIFY` and a removed poll. Then prove both tests fail without the poll and without the notification.
- **RF1-3.** `ScrapeSlotsTests`, `Given_A_Lowered_Limit_...`: after `first.Dispose()` assert that another `EnterAsync` is refused with
  `RateLimited`, which holds only while the waiter still waits.

## S06 hand-back (2026-12-21)

- **D35.** The request log redacts query values named like a secret, against 00 §7, which keeps the whole URL:
  confirmed.
- **D36.** `/openapi/v1.json` needs an API key: confirmed.
- **D37 → F2.** `AddActivity()` moves up behind `AddFetching()` in `FeatureRegistration.cs`, since Scraping uses `RequestLog`.
- **D38 → S10.** A fetch that throws carries its attempts in the exception, and the request log stores them. `proxy: always` without a
  proxy answers `invalid_request`.
- **D39 → S11.** S11 connects screenshots and actions in Scraping (`BrowserOutputs` goes, the image becomes a blob with a `/files`
  URL), with the rules for the fields of each action.
- **D40 → S27.** The sweep covers `RequestRecord` (`Retention:RequestLogDays`), `CachedPage` (`ExpiresAt`), blobs, `RobotsEntry` and host
  profiles.

## Review of S06 (2026-12-21)

All accepted, for S08 before its own work; it owns F:Scraping and F:Activity for them.

- **R6-1.** `Caching/PageSource.cs:43,63`: a slow cache write never turns a fetched page into a 408: cap the wait well under the time
  left and go on without it. Test: a write that hangs.
- **R6-2.** `Caching/PageQuery.cs:118`, `Requests/FetchMapping.cs:18`: a shared query fetches the URL **without** the tracking parameters
  its key drops, so nobody is served a page that reflects another caller's. Test: `finalUrl` and body with `mc_eid`.
- **R6-3.** `Requests/HeaderRules.cs:26`: header values outside ASCII are a 400.
- **R6-4.** `Caching/PageCache.cs:30`: reads get about 2 s, then count as a miss.
- **R6-5.** `Activity/ActivityRegistration.cs:16`: the log writer flushes after Wolverine has stopped (`StoppedAsync`).
- **R6-6.** `Activity/RequestEntry.cs:35`: `Options` is redacted for file tokens before it is cut.
- **R6-7.** `Caching/PageQuery.cs:61`: callers share a fetch whatever their timeout; a joiner whose time ends leaves alone, one that
  outlives the fetch's owner still gets the page. `IsStored` is OR-ed.

## S07 hand-back (2026-12-22)

- **D41 → S27.** `Browser:Sandbox = auto` of plan 80 is built with the image: Chrome's own sandbox where the kernel allows it,
  `--no-sandbox` with a loud log line and a health note where it does not. Until then Chrome runs without a sandbox, and code that
  escapes a renderer could go around the gateway. The image runs as a non-root user either way.
- **D42 → S10.** The judge also sees `NeedsScript` in a page with a little static text whose content comes from inline script
  (`quotes.toscrape.com/js` lost its quotes): for example under 1,000 visible characters and more inline script data than text. No
  climb for a short, complete static page such as example.com.
- **D43 → S10.** Profile folders that a killed Chrome left are removed at start, only those of Crawlstone's own prefix with no live process.
- **D44.** No disguise: `navigator.webdriver` stays true. Extra ladder steps and the settle rule of the report:
  confirmed.
- **D45 → S11.** Scraping reads `FetchOutcome.Warnings` and caches them with the page.

## Review of S07 (2026-12-22)

All accepted, for S10 before its own work. Paths under `Features/Fetching/`.

- **R7-1.** `Browsing/BrowserPool.cs:133,149,235`: a Chrome that dies while its start completes leaves a finished task as `_current`, and
  every later request spins on it, uncancellable. Clear it whenever it is spent; the loop throws on cancellation. Test with a held start.
- **R7-2.** `Ladder/Climb.cs:72`, `Ladder/LadderPlanner.cs:78,116`: a climb that ends without a page always has a failure to report. Tests:
  a download with little time left; `proxy: always` with one dead proxy.
- **R7-3.** `Browsing/PageVisit.cs:302`: a full-page shot always sets `Clip`: viewport width, `HighestShot` high. Test: a page a million
  pixels wide, and one that grows after it was measured. Must land before S11.
- **R7-4.** `Browsing/PageVisit.cs:163`: the `Crawlstone-Gateway` mark counts on http answers only.
- **R7-5.** `Browsing/BrowserPool.cs:178`: a Chrome that died but still reads connected ends in `BrowserLostException` and a relaunch.
- **R7-6.** `Robots/RobotsPolicy.cs:109,126,178`: robots.txt of a proxied fetch is reached through the same egress, never directly, and a
  failure on the proxy's side is not cached for others.
- **R7-7.** `BrowserIsolationTests.cs:35`: WebRTC over TCP too (`?transport=tcp`, a TCP candidate) against a listener that must stay silent.
- **R7-8.** `Ladder/HostProfiles.cs:39`: a host is learned after `Blocked`, `Empty`, `NeedsScript` or a reset connection, not after a
  timeout or a download that was cut.

## S08 hand-back (2026-12-22)

- **D46 → S15.** `zeroDataRetention: true` acts as `storeInCache: false` and adds a warning that the request log keeps the URL. Ignoring a
  privacy wish in silence would be wrong.
- **D47 → S15.** An unknown POST on the native API answers 404 problem+json, not the dashboard catch-all's 405. S15 may change
  `src/Crawlstone/Infrastructure/Http/` for it.
- **D48.** The contract tests that pin today's refusals (list in `ledger/reports/S08.md`) are changed by S11, S13, S15 and S20 as each
  feature arrives; that is no weakening.

## Review of S08 (2026-12-22)

All accepted, for the next slice that owns F:Compat (S11 or S15, whichever starts first), before its own work. Paths
under `Features/Compat/`.

- **R8-1.** `Requests/CompatActions.cs:34`: an action given as a bare string is a 400, not a 500 the SDK repeats. Test
  it.
- **R8-2.** `Requests/NamedOption.cs:20`, `CompatWaits.cs:25,36`, `UnsupportedOptions.cs:71`: strings with an unpaired surrogate are a 400,
  checked once after parsing. The native API gets the same test.
- **R8-3.** `UnsupportedRoutes.cs:27`: 405 only when a matching template exists and none of the matching ones takes the method.
- **R8-4.** `Requests/CompatProxies.cs:41`: no proxy is picked before the request is validated. S10 makes the picker tolerate unchecked
  values as well.
- **R8-5.** `AccountContractTests.cs:31` asserts the concurrency while a scrape is held, so a renamed field fails.

## F2 hand-back (2026-12-22)

- **D49.** Caps as F2 built them: 600,000 nodes (a 5 MB manual holds 326,000), `too_large` above, warnings for parts left out. R5-3 and the
  sibling part of R5-4 and R5-5 were wrong; the cause was AngleSharp's rescan at each removal, fixed.
- **D50 → S12.** A page can take 1.5 GB, and one page per core is read. The number of documents read at once becomes a runtime
  setting, `Content:ParallelDocuments`, default the smaller of the cores and one per 2 GB of the memory limit
  (`GC.GetGCMemoryInfo().TotalAvailableMemoryBytes`), at least 1. PDF and DOCX share it. Work a library goes on with after its
  timeout keeps its place until it ends.
- **D51 → S10.** A cached robots.txt failure does not outlive a change of the proxy settings (with R7-6).

## Review of F2 (2026-12-22)

All accepted, for S12 before its own work, which therefore runs as risky (strong, high). Reproduce RF2-1 and RF2-2 first: they were read
from the library's IL. Paths under `Features/Content/`.

- **RF2-1, high.** `Dom/HtmlDom.cs:24`: the placeholder `src` for `<video>` and `<audio>` comes before the page's own, so the real address is
  lost. Test: `<video src>`, `<audio src>`.
- **RF2-2, high.** `Dom/HtmlDom.cs:35`: formatting elements the parser opens again are not counted while it parses; 1 MB of
  `<b id=...>` followed by thousands of `<p>` makes tens of millions. Charge them before or during parsing, for example by a scan of
  the tokens that multiplies open formatting tags by blocks; the count after it stays as a backstop.
- **RF2-3.** `Markdown/CellFlattening.cs:22`: blank text is not scanned again per empty block; the loop checks the
  token.
- **RF2-4.** `Markdown/MarkdownWriter.cs:16`: lines times quote depth are bounded before `Render`, the length again before `Tidy`.
- **RF2-5.** Tests through `ContentReader` past `MaxWritten`, for HTML and Markdown (null and the warning), and for joined code lines.
- **RF2-6, RF2-7.** An own warning for joined code lines; a warning when links or images are cut at 100,000.
- The trap line that `ledger/reports/F2.md` proposes goes into CLAUDE.md.

## S09 hand-back (2026-12-22)

- **D52.** The routes stay as bootstrap and S09 have them: `/request-log`, `/api-keys`, `/audit-log`. Plan 60 §4 says otherwise and is wrong.
- **D53.** Single-key shortcuts are on, with the off switch; Ctrl+K works inside text fields: confirmed.
- **D54 → S22.** `/api-keys?action=issue`, which the palette opens, opens the dialog for a new key.
- **D55.** A builder that fixes the findings of a UX review does not count against the cap of 2, the hard cap of 3 stands: two running
  builders were measured at under 4 GB together, and the slice blocks a slot until it lands.
- **D56.** UX review of S09: BLOCK, once (no group named, error without retry). A fresh builder fixes both and the notes, a new `Select`
  among them; then a short second UX look at what changed.
- **D57.** Second UX look at S09: BLOCK, a new finding: fields lose letters when the server is 25 ms away or more. Ruling: fix it in the
  components with a convention test against the pattern, and prove it with `tools/qa/typing.js` at 25, 75 and 200 ms. When that script
  is clean, S09 lands without a third look. **For every UI slice:** the UX reviewer checks pages with 75 ms of added delay each way.

## S10 hand-back (2026-12-22)

- **D58.** Proxies as built: in-process administration, a password asked again when address or user changes, private proxy addresses
  refused at use, `Use: always` fails rather than going direct. All confirmed. `api.ipify.org` as the default test address: owner call 8.
- **D59 → S26.** An imported proxy that was never tested shows as "Not tested yet", not as available, and testing runs in parallel up to
  a bounded number, so that thousands of dead lines don't take hours. S26 owns F:Proxies for it.
- **D60 → S28.** The secrecy tests prove themselves with a planted leak; a proxy reached over TLS gets a test.

## Review of S10 (2026-12-22)

All accepted, for fix slice F3 (strong, high; owns F:Proxies, F:Fetching), before S11 and S26. Paths under `Features/`.

- **R10-1, high.** `Fetching/Http/HttpExchange.cs:79`: a site's own 407 rests the proxy, so a key holder with an own server can empty the
  pool. It is the proxy's fault only when a CONNECT through it answers 407 as well. Test: a site, and a robots.txt, that answer 407.
- **R10-2.** `Proxies/Health/ProxyHealthStorage.cs:66`, `Checking/ProxyChecks.cs:24`: a proxy waiting for its test is not queued again, here or
  by another instance; claim only what can be tested in the claim's time. D59's parallel limit belongs here.
- **R10-3.** `Proxies/Importing/ProxyLineParser.cs:54,66`: a password of digits must not become the port and end up in clear. When both
  sides parse as an address, take the one with an IP or a dotted host; still open: refuse the line, without quoting it.
- **R10-4.** `Fetching/Robots/RobotsPolicy.cs:157`: a proxy that accepts and closes is the proxy's failure: reported, and the next is tried.
- **R10-5.** `Fetching/Http/HttpExchange.cs:84`: when a proxy forbids the probe's CONNECT, the site's 502, 503 or 504 stands and is judged.
- **R10-6.** `Fetching/Judging/PageJudge.cs:77`, changing D42: count only the text of string literals in inline script, and only when it
  outweighs the visible text; a climb from this rule alone does not teach the host. Tests: `quotes.toscrape.com/js` in shape climbs, a
  short contact page with a WordPress head doesn't.
- **R10-7.** `Fetching/PageFetcher.cs:36,134`: a refusal after an attempt carries the attempts (D38).
- **R10-8.** `Proxies/Health/ProxyHealth.cs:80`: an older success does not wipe a newer failure; keep `LastFailureAt`.
- **R10-9.** `Fetching/Browsing/ChromeRecords.cs:40,62`: one folder that can't be deleted doesn't end the sweep; its note goes last.
- **R10-10.** `LadderTests.cs:178` also asserts a lower bound of the share.

## Code review of S09 (2026-12-22)

All accepted, for fix slice F4 (feature; owns `src/Crawlstone/Components/`, `src/Crawlstone/wwwroot/`, their tests, `tools/qa/`), before S21. Paths under
`Components/`.

- **R9-1, high.** `Ui/Forms/Select.razor:46`, `Ui/Overlays/Combobox.razor:57`, `CommandPalette.razor:97`, `DropdownMenu.razor:62,89`: hovering
  and the wheel send every event to the server. A small JS listener calls .NET only when the hovered option changes, or CSS does it.
  Test with a count of circuit messages in `tools/qa`; a convention test refuses `@onpointermove`, `@onmousemove`, `@onwheel`, `@onscroll`.
- **R9-2, R9-3, R9-4.** `DropdownMenu.razor.cs:119`, `CommandPalette.razor.cs:170`, `Select.razor.cs:122,242`, `Combobox.razor.cs:133`: the chosen
  and the active item are kept as the item, never as its index, or a list that changes in between runs another item's action, such as
  "Revoke". Tests: the list changes during the await, shrinks, and reorders.
- **R9-5, R9-6, R9-7.** One shared base for JS modules: caches the import task, tolerates `JSException`, `JSDisconnectedException` and
  `TaskCanceledException`, releases everything on dispose, also during a pending import. `PreventedKeys`, `ClipboardModule`,
  `OverlayModule`, `CommandCenter` and `ShellLayout` use it.

## S14 hand-back (2026-12-22)

- **D61.** S14 came back with one red test, a race in S10's `ProxyHealthWriter.FlushAsync`. It is fixed in the product code before S14
  lands; nothing lands on a red suite.
- **D62 → S21.** The request log's `Target` shows a search's query (`RequestEntry` gets a way to describe a search), redacted like a URL.
- **D63.** SearXNG's `general.contact_url` stays unset; the operator may set it to enable Wikipedia. Fallback per source: confirmed.
- **D64.** `scripts/dev-services.sh` runs from the main checkout only.

## S12 hand-back (2026-12-22)

- **D65 → S16.** `Scraper.ReadAsync` passes `run.Request.Content with { Documents = run.Request.Documents }`; until then `documents.parse` and
  `documents.maxPages` have no effect. The patch is in `ledger/reports/S12.md`; add an Alba test with a PDF.
- **D66.** PDF and DOCX are read in a child process with a 1 GB heap and no secrets: confirmed, since a 781-byte PDF ends PdfPig's
  process with a stack overflow. S27 checks it inside the image, counts its memory in the sizing, and documents 4 GB as the least.
- **D67.** Limits of 50 MB and 60 s per document, heads and feet dropped from 60 % of the pages on, no page limit for Word: confirmed.
- **D68 → S28.** 500 to 1,000 formatting blocks that a parser opens again still take up to 18 s and 1.8 GB within the budget: lower their
  charge limit, if real pages allow it.

## Review of S12 (2026-12-22)

All accepted, for S13 before its own work; it owns F:Content for them. Paths under `Features/Content/`.

- **R12-1.** `ContentReader.cs:34`: once the kind is known, everything but PDF and DOCX falls under `MaxBodyBytes` again. Test: HTML with
  `<!--%PDF- -->`, text that starts with a zip mark, both a byte over the limit.
- **R12-2.** `Reading/MetadataText.cs:10`: control characters are dropped from metadata; U+0000 breaks jsonb. Test: a NUL in a PDF title and
  in an HTML one.
- **R12-3.** Tests: the child is gone soon after a cancellation; its environment holds only the allowed names.
- **R12-4.** `Documents/Word/WordParser.cs:66`: depth and size are checked for every part with an XML content type.
- **R12-5.** `Documents/Pdf/PdfFilters.cs:24`: LZW and RunLength output is bounded like Flate; running out of memory is never "scanned".
- **R12-6.** `Documents/DocumentProcess.cs:36`: the three streams are disposed.
- **R12-7.** `Documents/DocumentProcess.cs:46,120`: a bounded head of stderr is logged; an exit that is not the parser's (137, a missing
  runtime) and a `dotnet` that isn't found answer `internal`, never "damaged".
- **D69 → F3.** Left open by S14's second run: a page report cancelled while its write commits can count a failure twice; health of a
  removed proxy stays when it wasn't resting. F3 closes both: removal takes the health lock and deletes the health.

## Review of S14 (2026-12-22)

All accepted, for S15 before its own work; it owns F:Searching for them.

- **R14-1.** `SearXngProvider.cs`: `"results": null`, or any other shape than expected, is a bad answer that falls back, never a 500.
- **R14-2.** `Pipeline/HitScraper.cs`: a cancellation inside one scrape fails that hit; only the search's own deadline or caller ends it all.
- **R14-3.** `SearchRequestRules.cs`: scrape options of hits get every check a scrape gets, before a provider is asked.
- **R14-4.** `Pipeline/ProviderCooldowns.cs`: a failure of a call made with an old key doesn't rest the provider with the new one.
- **R14-5.** On 429 a provider rests for its `Retry-After`, or 5 s without one; other failures as today.
- Also tests for the 8 MB cap and for `ScrapeConcurrency`.

## F3 hand-back (2026-12-22)

- **D70 → S27.** The VM's own Chrome moved to 159, Crawlstone's stays 158 (`Dockerfile`, `ChromeIdentity`), so one `BrowserRequestTests` test is
  red on any commit with the VM's Chrome; seen on main at 40029a3. Suites run with `CHROME_PATH` at the Dockerfile's version (`RESUME.md`,
  Machine facts). The test stays as it is. S27 moves both versions together.
- **D71.** A proxy that breaks off is suspected and tested at once instead of counted as failed, since a site can cause the same: confirmed,
  with 50 tests at once and 100 claims per instance. Without a test page a suspicion has no effect: confirmed.
- **D72 → S28.** An instance that ends in the middle of an import loses its queued tests. Whether a site's 407 makes .NET send a stored
  password through a proxy that never asked for one is open; the F3 review looks at it.

## Review of F3 (2026-12-22)

RF3-1, 2, 3, 5 and 6 go to fix slice F5 (strong, xhigh) in the next free slot; RF3-4 and RF3-7 to S11 before its own work. Paths under `Features/`.

- **RF3-1, high.** `Proxies/Checking/ProxyCheckQueue.cs:50`, `Proxies/Health/ProxyHealth.cs:95`: an id leaves the queue when its test starts,
  so tests of one proxy overlap and each failure doubles the rest. An id stays known until its result is written; a suspicion tests no
  proxy that is resting, on any instance; claimed wake tests still run. Test: many suspicions at once give one test and one rest.
- **RF3-2.** A failed test after a suspicion counts toward `FailuresToRest` instead of resting at once, since a site can use up a proxy's
  connections. A flood of suspicions costs a bounded number of tests per proxy and time.
- **RF3-3.** `Proxies/Importing/ProxyLineParser.cs:22,50`: with a scheme, the address is what stands behind the last `@`. A bare line whose
  sides both read as an address is refused without quoting it, dotted names included; this changes R10-3. Never store what may be a password as
  host or port.
- **RF3-4 → S11.** `Fetching/Judging/ScriptText.cs:77`: literals in scripts written without spaces (Chinese, Japanese, Thai) count too.
- **RF3-5.** `Fetching/Http/PoolWebProxy.cs:13`: over a plain-http proxy to a plain-http page, a site's 407 can make .NET resend with the
  proxy's password, which reaches the site if the proxy forwards the header. Reproduce it first with the test proxy. Then a site must never
  receive it: the smallest fix that proves it, without breaking proxies that ask for a password. No such fix: say so, keep the finding for S28.
- **RF3-6.** `Fetching/Http/HttpTunnel.cs:24`: a proxy that accepts and closes counts as failed once no tunnel has opened within `Memory`,
  as D71 assumed.
- **RF3-7 → S11.** `Fetching/Judging/ScriptText.cs:34`: an escaped slash in a regex, or a quote in one, doesn't hide the rest of a script.

## F4 hand-back (2026-12-22)

- **D73.** Enter runs the palette's highlighted first command when the one moved to is gone, and menu items and commands are matched by
  their text: confirmed. The new `src/Crawlstone.Tests/Testing/Extensions/PointerExtensions.cs` lay outside F4's paths and undeclared: accepted.
- **D74 → S28.** `LargePageTests` (the five-megabyte manual) met its 30 s limit once in a suite at load 7.7 and passed alone. Find what is
  slow or make the test independent of the load; never just raise the limit.

## Review of F4 (2026-12-22)

All accepted, for S21 before its own work; it owns the paths for them. Paths under `Components/Ui/`.

- **RF4-1.** `Overlays/DropdownMenu.razor:55,81`: an item removed on a live update leaves `_elements` without the active index, which ends the
  circuit. Key the item elements so that each keeps its own reference. bUnit test: a separator, and the first item removed.
- **RF4-2.** `Primitives/Occurrence.cs:23`, narrowing D73: among items with the same text, a changed number of them means the chosen one is gone,
  so nothing runs. Test: two "Revoke" items, the first active and then removed, before Enter.
- **RF4-3.** `Primitives/JsModule.cs:21,39`: nothing is imported after the dispose.
- **RF4-4.** `wwwroot/js/pointer.js:35`: an option that didn't become active may be told again.
- **RF4-5.** `CommandPaletteTests.cs:640`: the expected command is not the first available one.
- **RF4-6.** `CLAUDE.md` (Traps): a change of `pointer.js` runs `tools/qa/hover.js`, since no suite test runs the
  script.
- **RF4-7 → S21, first.** `JsModuleTests.Given_Calls_While_The_Import_Is_Pending_They_Share_It` failed once in 14 runs, under load: two calls
  that wait for one import came in the other order. Decide whether callers on a circuit need the order: then `JsModule` keeps it; if not, the
  test asserts only what its name says.

## S16 hand-back (2026-12-22)

- **D75.** A key sees and cancels only its own jobs, others answer 404; pages of an expired job answer 404 with the reason;
  `X-Idempotency-Key` works on the native batch for 24 h; concurrency above the setting is lowered: all confirmed.
- **D76 → S17.** A page that kills the process is fetched again after every start. A page gets a bounded number of starts, then fails with a
  reason, so that a job always ends. S17 also tests two instances on one database, and a cancel that comes in on the other one.
- **D77 → S28.** Two flakes seen by S16, causes open: `ApiKeyUsageTests.Given_Two_Instances_That_Stop_The_Uses_Of_Both_Add_Up`, where a write
  that fails during disposal after its commit may count uses twice, and `PageThroughProxyTests`, 15 red in one run ("proxy refused the
  connection").

## Review of S16 (2026-12-22)

All accepted, for S17 before its own work, together with D76. Paths under `Features/Jobs/`.

- **R16-1.** `Running/PageRunner.cs:79`: waiting for a slow host (robots `Crawl-delay`) uses up a page's timeout and the workers. A job keeps
  no more pages of a delayed host under way than can start in time. Inside F:Jobs if possible; a change in F:Scraping or F:Fetching is
  reported instead, since S11 may own them then. Test: a batch on a site with a crawl delay ends without a page timed out unfetched.
- **R16-2.** `JobSweepTests.cs:95`: the test lets the retention pass on the clock after a real end, so it covers `PagesExpireAt`.
- **R16-3.** `PageRedeliveryTests.cs:29`: a second `RunningPages.BeginAsync` waits for the first, then goes on.
- **R16-4.** `Running/JobSweep.cs:88`: a job whose pages wait behind other jobs is not revived.
- **R16-5.** `JobReader.cs:67,129`: expiry is checked again after the read; pages lost in between answer 404, never a short list.

## F5 hand-back (2026-12-22)

- **D78 → F6.** RF3-5 reproduced: over a plain-http proxy a site that answers 407 gets the proxy's password, even from a proxy that never asked.
  F6 sends it only when the proxy itself asks (about 60 lines, see `ledger/reports/F5.md`). What stays open, a proxy that asks and then forwards
  every header, is owner call 9.
- **D79 → F6,** taking the first half of D77 out of S28. `ApiKeyUsageTests.Given_Two_Instances_That_Stop_The_Uses_Of_Both_Add_Up` was red in full
  runs of S16 and S21 under load. Find the cause in `ApiKeyUsageWriter`: uses are neither lost nor counted twice at shutdown.
- **D80.** F5's stricter import confirmed: a line whose login could be the address is refused, also with a scheme. A suspected proxy is tested
  at most once in 30 s by all instances together, and again without another page.

## S21 hand-back (2026-12-22)

- **D81.** New requests wait behind a button, a search outage is inferred from the log, and Activity reads `JobReader` and `ProxyCatalog`:
  the default holds until the code review. The slice lands after its UX review, and with only the test of D79 red.

## Review of F5 (2026-12-22)

All accepted. RF5-1 goes to F6, which runs and owns the path; the others to S26 before its own work. Paths under `Features/`.

- **RF5-1 → F6.** `Fetching/Http/ProxyContacts.cs:34`, narrowing RF3-6: with a test page set, a break-off stays a suspicion, however old the last
  contact, and the test and its 30 s round settle it. It counts at once only without a test page. Test: a dead site behind three idle proxies
  that close the connection rests none of them, a dead proxy still rests.
- **RF5-2.** `Proxies/Importing/ProxyLineParser.cs:10,12`: the refusal names the form that works, `http://user:password@host:port`.
- **RF5-3.** `Proxies/Importing/ProxyLineParser.cs:53`, narrowing RF3-3: a reading with a port over 65535 drops out, and an IP address is always the
  host, never a user name, so `203.0.113.7:8080:anna:1234` is read. Dotted names stay ambiguous.
- **RF5-4.** `Proxies/Checking/ProxyCheckQueue.cs:54`: an entry that waits is not run beside a member's own test. Test: queued first, then tested.

## UX review of S21 (2026-12-22): BLOCK at d4b4dfe

A fresh builder fixes these in the S21 worktree (`docs/qa/S21/README.md` there has the details), then a fresh UX review, then the landing.

- **UX21-1.** Request log, host and URL filters: the page's own navigation never overwrites newer typing. Test with 75 ms delay, `tools/qa/typing.js`.
- **UX21-2.** The result and kind filters show the value of a link such as `outcome=failed`, in any case of letters.
- **UX21-3.** The sheet's title is clamped; the whole target stands in the body.
- **UX21-4.** No clipped cell at 1440, 1024 and 768 without its whole text within reach; columns fit their words.
- **UX21-5.** Prerendering goes off for the whole app (`Components/App.razor`), as P18 says. Check the theme's first paint, the reconnect
  banner and the first load of every page that exists.
- **UX21-6,** from the notes: the "No host" link filters to entries without a host; the reason filter gets its label; "Try again" everywhere;
  a visible skeleton; the sheet's footer aligned; copying says so; no false "page was cut" in the demo data; the console's 404 found.
- Not fixed on purpose: a running job links to `/jobs` until S25; phone width is not required.

## F6 hand-back (2026-12-22)

- **D82.** A proxy gets its password on plain-http pages only after it asked itself, for a probe of `http://nobody.invalid/`: confirmed. NTLM and
  Negotiate challenges no longer get it. A proxy that asks and forwards every header stays owner call 9.
- **D83.** D79 was a fault of the product: a second stop returned before the first had written. Closed. The rest of D77, 15 red
  `PageThroughProxyTests` in one run, may come from ports two tests share (`DeadPorts.Next()`): S28 checks its other callers.

## Review of F6 (2026-12-22)

All accepted, for escalation F7 (strong, xhigh), launched before anything else in the first free slot. Paths under `Features/`.

- **RF6-1, high.** `Fetching/Http/EgressNetwork.cs:115`, `CarriedAnswers.cs:21`: a probe that times out, breaks off or is answered 429 or 5xx
  says nothing about the password, yet counts as "does not ask", and the proxy's own 407 becomes the page, or a robots.txt without rules.
  Only a clear answer decides. Without one the last clear answer goes on counting, else the attempt fails as a suspicion of the proxy and the
  next one is tried. One probe per address at a time. No case of F5's table opens again.
- **RF6-2.** `Fetching/Http/ProxyContacts.cs:38`, `Proxies/Checking/ProxyChecks.cs:116`, narrowing RF5-1: when the test of a suspicion can't tell,
  because the test page doesn't answer directly either, break-offs count again as without a test page.
- **RF6-3.** Tests: a probe that hangs, that closes, that gets a 429; what is remembered ends; a suspicion whose test can't tell.

## S17 hand-back (2026-12-22)

- **D84.** A caller's headers go only to the site a crawl names, never to external links or from https to http; a start that redirects to
  another domain takes the crawl there; `/docs` without a slash covers the host, as plan 40 §4 says; skipped pages use up `limit`; a page
  with a pattern over 5 s fails the crawl: all confirmed.
- **D85 → S30.** The public suffix list (MPL 2.0, unchanged, `Features/Jobs/Crawling/Suffixes/`) gets its line in the README's notices, and how
  to refresh it in the docs.
- **D86 → S18.** `SitemapReader` and `PublicSuffixes` are ready for the map; what both need moves to `Infrastructure` or a contract, so that
  F:Mapping doesn't reach into F:Jobs. S18 gets the paths for it.
- **D87 → S20.** Pages that robots.txt closes are `Skipped` in a crawl and `Failed` in a batch; the facade tells both the way Firecrawl does.

## Review of S17 (2026-12-22)

RS17-1 to RS17-8 go to escalation F8 (strong, xhigh), after F7 and before S19. Paths under `Features/Jobs/`.

- **RS17-1, high.** `Running/HostPace.cs:26`, `Running/PageRunner.cs:70`: one scrape per slow host at a time, its turn held from the start to the end of
  the scrape, so that redirects and the wait for a slot don't pile pages up at the fetcher's gate. Pages that wait for slow hosts don't fill the
  queue for other jobs. Test: a crawl delay, a window of 5 and URLs that redirect once; no page times out unfetched.
- **RS17-2, high.** `Crawling/Sitemaps/SitemapParser.cs:96`: reading stops below a small depth, before memory grows with it. Test: a small gzip of
  deeply nested elements costs little memory and time.
- **RS17-3.** `Crawling/Sitemaps/SitemapReader.cs:53`: files read plus files waiting stay under `MostFiles`.
- **RS17-4.** `Running/PageRunner.cs:50`: a page that was under way when the process ended runs alone, so that only the killer keeps counting.
- **RS17-5.** `Crawling/CrawlScope.cs:16`: the roots go through the same normalization as the links.
- **RS17-6.** `Crawling/CrawlExplorer.cs:67`, `Crawling/PathPatterns.cs:20,74`: patterns are built once per job; a large sitemap alone fails no crawl.
- **RS17-7.** `Crawling/Sitemaps/SitemapReader.cs:69`: sitemap requests keep the host's crawl delay.
- **RS17-8.** `Running/JobMessages.cs:15`: only the page messages count as open, so S19's deliveries don't hold up the sweep.
- **RS17-9.** The default of `ignoreQueryParameters` stays as plan 10 §5.2 implies: owner call 10.
- **RS17-10, rejected.** `maxDepth` can depend on which way is found first. Exact depths need a crawl level by level; the docs say so (S30).

## Second UX review of S21 (2026-12-22): BLOCK at ffdc74a, UX21-1 to 6 closed

A builder fixes these in the S21 worktree. UX21-7 needs no third full UX review: the builder shows it in the running app, the orchestrator runs
its test, then the slice lands.

- **UX21-7.** `Features/Activity/RequestLogReader.cs`, `CountSinceAsync`: the newest row shown is never counted as new. The clock has 100 ns, the
  database microseconds. Test: a time whose seventh digit is 5 or more, and two entries of the same moment.
- **UX21-8.** The new-requests button doesn't push the table down.
- **UX21-9.** At 1440 the address gets the spare room of "Fetched"; `70vh` becomes a token or goes; the copy toast doesn't cover the sheet's buttons.

## F7 hand-back (2026-12-22)

- **D88.** A 407 counts as the site's only once a tunnel to it opened with the same login; "it asked" is remembered for an hour at most, a clear
  "does not ask" not at all; without a test page a proxy that closes on the question counts as failed after two idle minutes: confirmed.
  Digest-only proxies are owner call 11. The table of proxy states in `ledger/reports/F7.md` is the reference for any later change.

## Review of F7 (2026-12-22)

For fix slice F9 (risky; strong, high), which also takes RF3-4 and RF3-7 from S11 and RF5-2 to RF5-4 from S26. Paths under `Features/`.

- **RF7-1.** `Fetching/Http/CarriedAnswers.cs:41`: when a proxy forbids the tunnel to port 80, port 443 is asked before a 429 counts as the site's;
  a 429 of the proxy there is the proxy's. A site without https keeps its own answer.
- **RF7-2.** `Fetching/Robots/RobotsPolicy.cs:200`: what a plain-http proxy carried as robots.txt is stored and shared only for 2xx, 404 and 410,
  so that a proxy's own 402 or 403 doesn't switch a site's rules off for a day.
- **RF7-3, table only.** A proxy that tunnels to 443 alone, before an http-only site that answers 407, stays a suspicion; the table in
  `ledger/reports/F7.md` gets the row. Too rare for more code here.
- **RF7-4.** `Fetching/Http/ProxyLogins.cs:20`: the shared question runs on the connect timeout, a caller waits 2 s for it, and a late yes counts.
- **RF7-5.** `Proxies/Checking/ProxyTestability.cs:22`: "can't tell" ends after 10 minutes.

## S21 lands (2026-12-22)

- **D89 → S22 to S26.** Text filters kept in the address use `FilterInput`; new rows are counted against the ids shown, never by time; demo data is
  added with `services.AddDemoData<T>()`.
- **D90 → S28.** Keyset paging compares a cursor of 100 ns with the database's microseconds; one row of the same microsecond could be skipped.

## Review of S21 (2026-12-22)

RS21-5 goes to S19, which owns F:Jobs; the others to escalation F10 (strong, high), before S22 and S23, which copy the pattern. Paths under
`Features/Activity/`.

- **RS21-1, high.** `Pages/RequestLogPage.razor.cs:175`: a live update never cancels a first page that is loading, and an empty result is reloaded
  only when something new matches. Test: a held load and two updates; an empty filter under steady traffic.
- **RS21-2.** Same file, `:167,187,196`: the count is reset when the new page lands, not only at the click.
- **RS21-3.** `RequestLogReader.cs:42,91`, `ActivityRegistration.cs:34`: every query of the live path is bounded in time and rows, one count per tab at
  a time (`LiveRefresh`), prefix filters and the common filters have an index. Shown with EXPLAIN on 100,000 entries.
- **RS21-4.** Host tests for both notices (2 and 3 failed searches), the running jobs, and the time, type and reason filters.
- **RS21-5 → S19.** The demo jobs move to an `IDemoData` of Features/Jobs, and Activity asks for running jobs through a contract of its own that
  Jobs implements (`IRunningJobs`). This settles D81.
- **RS21-6.** `:118`: loading until the provider is set, never "No requests" first.
- **RS21-7.** `ActivityReader.cs:98`: failures are counted over the same 24 hours their link opens.
- **RS21-8.** `ActivityReader.cs:30`: the shared cache is one reference.

## F8 hand-back (2026-12-22)

- **D91.** The gap of a slow host counts from the end of a page; its sitemaps may be read for up to 10 minutes before other pages start; two
  instances each keep their own pace: confirmed. S18 passes its own `Enter` to `SitemapReading`.
- **D92 → F9.** `RobotsPolicyTests.Given_A_Proxy_That_Fails_On_The_Way_To_A_Moved_Robots_Txt_The_Caller_Learns_It_Was_The_Proxy` was red once in a
  full run ("took the" for "refused the"), probably a race in `TestProxy.TakesOneConnection`. Find the cause.

## Review of F8 (2026-12-22)

For S19 before its own work, with RS21-5. Paths under `Features/Jobs/`.

- **RF8-1.** `Running/PageRunner.cs:85,93`: a crawl's start page counts a start only while it is visited, not while it waits for sitemaps. Test: one
  that waits has `Starts` 0.
- **RF8-2.** `Running/Visits.cs`: visits that hold a slow host's turn take at most half of the workers, taken after the turn and before the slot.
  Test: as many slow hosts with redirects as workers, and a fast job goes on.
- **RF8-3.** `Crawling/CrawlPatterns.cs:12,30`: the cache is bounded by the patterns it holds; crawls without patterns take no entry.
- **RF8-4.** `Running/Visits.cs:18`: a suspect start goes alone for one sitemap file at most, and holds no host's turn while it waits for that.
- **RF8-5.** `PageSlotsTests.cs:82,122,143`: asserts on state set under the lock, so that a page wrongly let in fails the test.
- **RF8-6.** A host test shows that the pages of a crawl use the cached patterns.
- **RF8-7, words only.** Pages with `delayMs` share the waiting queue with slow hosts: the report and the trap say so. Over 2,048 is beyond today's use.

## S11 hand-back (2026-12-22)

- **D93 → F11, after the S11 review.** A scrape's actions never run twice: once the first action has begun, no other rung, proxy or retry starts
  over, since a form may have been sent. The caller gets the failure, with what had been done. A caller can't ask for more yet.
- **D94 → S19.** Screenshots and actions in batches and crawls: `Jobs/JobReader` makes the `/files` links absolute, then `BrowserOutputs` goes from
  `JobRules`. The files of a job live as long as its results.
- **D95 → S28.** `SlowHostTests.Given_Two_Instances_At_One_Slow_Host_No_Page_Runs_Out_Of_Time` was red once: the test site's robots.txt answered 502
  after 10 ms. Cause open.
- **D96.** Caller scripts run in an isolated world; a click that downloads fails with 422; an action has 30 s at most: confirmed.

## Review of S11 (2026-12-22)

All accepted, for escalation F11 (strong, high), in the first free slot. Paths under `Features/`.

- **RS11-1, high.** `Searching/SearchRequestRules.cs:58`, `PostSearchEndpoint.cs:29`: a search refuses `actions` for its hits, since they would run on every
  site found; screenshots are allowed and their links are absolute.
- **RS11-2, high.** `Fetching/Browsing/CallerScript.cs:18,65`: the size check uses nothing the script can replace, and the size and shape of what
  arrives are checked in .NET as well; a script's result never causes a 500.
- **RS11-3.** `:73`: a result nested too deep, or with an unpaired surrogate, is a 422 that names the action.
- **RS11-4.** `ActionRunner.cs:253`: a PDF is bounded while it is made, not after.
- **RS11-5, RS11-6, RS11-9.** `PageVisit.cs:105`, `ActionRunner.cs:155`, `Scroll`: a page that turns into a download after actions is a 422; a click on
  `all` reaches its 100; scrolling moves the element that was waited for, or fails.
- **RS11-7.** `Compat/Requests/CompatOptionsMapper.cs:30`: a refused `/v2` scrape is in the request log with its URL.
- **RS11-8.** `ScrapeContractTests.cs:214` asserts each typed value; the review's list of behaviour without a test gets tests.
- **D93, every way in:** `Ladder/LadderPlanner.cs:69,99,100,122`, `PageFetcher.cs:76`, `Browsing/BrowserRung.cs:50,84`, `ActionRunner.cs:89`. One place decides: once an
  action began, the attempt is the last. A failure after that is no 5xx, 408 or 429 on `/v2`, which its SDK would send again.

## F10 hand-back (2026-12-22)

- **D97.** The six indexes of the request log (158 instead of 84 µs per insert, behind the answers) and the cache that keeps its first page:
  confirmed. The activity page's failures cover the last 24 hours, its sentence and chart 24 clock hours: left so, S28 may align the sentence.
- **D98 → S22 to S26.** Live tables use `LiveRows<TItem>` with `NewRowsButton`, other live pages `LiveRefresh`; `tools/qa/live.js` checks them.

## Review of F10 (2026-12-22)

RF10-1, 3 and 5 go to S22 before its own work, RF10-2 to S25, RF10-4 to S27.

- **RF10-1.** `Infrastructure/Live/LiveRefresh.cs:67`, `Components/Ui/DataDisplay/LiveRows.cs:82`: a refresh or count that fails is logged each time and
  never lost with a discarded task. Test: two failures under updates give two warnings.
- **RF10-2 → S25.** `LiveRows` can refresh the rows on screen in place, by their ids, without a skeleton or a jump, so that a running job moves.
  Never `ShowNew` on each update, which is RS21-1 again. S22, S23 and S26 don't need it.
- **RF10-3.** `Features/Activity/LoggedText.cs:24`: a stored host has at most 253 characters, or its index refuses the entry and the request is
  missing from the log. Test: a scrape with a host of 3,000 characters is in the log.
- **RF10-4 → S27.** The operations guide says that indexes added by an upgrade are built at start, and how to build them by hand first on a log of
  millions of entries. S27 checks what the start does when that takes longer than the command timeout.
- **RF10-5.** `LiveRowsTests`: a count held across a retry of the same filter ends in `NewCount` 0.
- **RF10-6, left so.** The reload of an empty table has Npgsql's 30 s limit; it is bounded in rows.

## F9 hand-back (2026-12-22)

- **D99.** A 4xx a proxy carried for a robots.txt, other than 404, 410 and 429, counts for that proxy alone for one minute; an IP address beside a
  dotted name stays ambiguous on import; a script's text counts minus a hundredth of its length, so that an inlined jQuery sends no short page
  to the browser: confirmed.

## Review of F9 (2026-12-22)

All accepted, for S26 before its own work. Paths under `Features/`.

- **RF9-1.** `Fetching/Robots/RobotsPolicy.cs:41,136`: the one-minute refusals get a small cache of their own, or a full cache asks for every page.
- **RF9-2.** `Fetching/Judging/ScriptText.cs:38`: the hundredth taken off a script's text is capped at about 1,000 letters.
- **RF9-3.** `Proxies/Importing/ProxyLineParser.cs:136,229`: `proxy.test:808000:anna.b:7391` is refused, since its only reading has a login that looks like
  an address.
- **RF9-4.** Tests: two users of one proxy address don't share a refusal; a yes that comes during the page's tunnel; a caller that gives up.

## F11 hand-back (2026-12-22)

- **D100.** `ActionProgress` alone decides that an attempt was the last. `/api/v1` keeps 502 for a connection that fails after an action, with how many
  actions had run; a challenge page that was there before the first action gets the actions and no further rung: confirmed.
- **D101 → S19.** A script's result can hold U+0000, which jsonb refuses: it must not fail the save of a job's page. If S19 leaves D94 out, S20.
- **D102 → S28.** A flood of `console.log` by any page took Playwright's process to 696 MB: bound it. A script's own `fetch` POST over https can be
  sent again by Chrome when a reused connection breaks: a line in the docs (S30), no code.

## Review of F11 (2026-12-22)

RF11-1 to RF11-3 go to escalation F12 (strong, xhigh), a small run beside S19. Paths under
`Features/Fetching/Browsing/`.

- **RF11-1, high.** `CallerScript.cs:77,103`: after a click to another site a script can be answered as done although it never ran. The runner belongs to
  one document, not to a context's number, and `undefined` is answered only when the script has started. Test: script, click to another site, script.
- **RF11-2.** `CallerScript.cs:193`: an unpaired surrogate is found however it is written (`JSON.rawJSON`, capitals), before the answer is built.
- **RF11-3.** `RequestHook.cs:85`: tunnels are renewed only for a scrape with actions, so that ordinary pages lose no streams.
- **RF11-4 → S30, words only.** Beside a page with other traffic Chrome can still send a form again when a connection breaks; the docs say so with
  D102. A selector, up to 100 characters, stands in error messages and the request log: left so, the docs advise against secrets in it.

## S19 hand-back (2026-12-22)

- **D103.** Webhooks are stored rows with a sender of their own instead of `DeliverWebhook` messages, so that one dead receiver holds up nobody;
  what waits for a silent receiver is given up together after about 21 minutes; after a SIGKILL a page with actions fails: confirmed.
  Defaults on content are owner call 12. The changes in Features/Scraping and Infrastructure/Blobs that D94 needed: accepted.
- **D104 → S20.** The facade starts jobs with `JobFacade.Compat` and registers `IWebhookDocuments`; until then the `data` of a compat event is empty.
  Its file links get their host there.
- **D105 → S25, S23.** The jobs pages show deliveries from `WebhookDelivery`; the signing secret is rotated through `WebhookSecret.RotateAsync`, on the
  settings page.
- D95 is closed: the test's second instance went through the VM's proxy, whose 502 counted as a page.

## Review of S19 (2026-12-22)

For escalation F13 (strong, xhigh), the first launch of the next session, after F12 has landed. Paths under `Features/Jobs/`.

- **RS19-1, high.** `Requests/JobRequests.cs:97`: a crawl drops a caller's headers for other sites and from https to http, but not the actions, so a login
  action can type its password into another site. Actions run only where the headers may go. After a redirect the address that was reached is
  checked before the first action, in the browser rung; a page off the named site is read without them. Later navigations by the actions
  themselves are the caller's own. Tests: an external link, a redirect to another site, http on the same host, each with a page that records
  what was typed.
- **RS19-2.** `Webhooks/WebhookClient.cs:55,66,110`: Crawlstone's own failures (secret unreadable, `AllowHttp` off) aren't the receiver's silence.
- **RS19-3.** `JobStarter.cs:88`: `job.started` tells the real `total`.
- **RS19-4.** `Webhooks/WebhookLaneChange.cs:90`: every event given up is counted, and the number is logged.
- **RS19-5.** `Webhooks/WebhookSender.cs:179`: the settle of an answered batch is tried again after a failed commit; the report's claim is corrected.
- **RS19-6.** `Running/PageRunner.cs:99`: the mark of a page goes right after a scrape in which no action began.
- **RS19-7.** `PageActionsTests.cs:93`: two instances run the same page through `IPageRunner`, and the site sees one visit.
- **RS19-8.** `Running/JobChange.cs:116`: a cancel also drops the events that still wait, so that cancelling stops calls to a wrong receiver.
- **RS19-9.** Fairness between keys: owner call 13.

## F12 hand-back, and the end of the session (2026-12-22)

- **D106.** A script whose page left while it was still queued fails the scrape with 422, since a second run could send a form twice: confirmed.
- **D107 → F13, first.** `WebhookLaneTests.Given_A_Job_Whose_Request_Can_Not_Be_Read_Its_Events_Are_Given_Up` is red in 3 of 5 runs alone, on main since S19:
  `Delivered` for `GivenUp`. Perhaps the test's patch of the job is overwritten by a save still under way; not proven. Find out whether the
  product can lose such a write as well.
- **D108 → S28.** The orchestrator's whole suite on the landed F12, run in three parts at once beside `dotnet format`: 4,343 tests, 4 red. D107;
  `LargePageTests` (D74) and `HostileInputTests` (`<pre>a</pre>`) at their 30 s limit, and one `EgressGatewayTests` case (502 for a GET that breaks
  off). The last three were green alone (47 of 47, and 5 of 5 runs), so they depend on load.

## Remote builders (2026-12-22)

- **D109.** Owner's decision, asked and answered in the bootstrap session: three more builders run as cloud sessions of their own and may push
  temporary `slice/...` branches to origin, against §11 of the brief. S15, because S20 and all after it wait for it, S23 and S26, because
  their paths touch neither F13 nor S22. S18 was the owner's first idea but waits for F13. How it works: `RESUME.md`, Remote builders.

## Review of F12 (2026-12-22)

No high finding. All three go to F13, which owns the paths and is running, as its last items; what it leaves goes to S28. Paths under
`Features/Fetching/Browsing/`.

- **RF12-1.** `CallerScript.cs:41,93,162`: a script can perhaps reach the binding through a child frame and claim that the next script began. Not seen
  in Chrome yet: the test decides first. The word becomes a token nobody can guess, and only a match counts. Test: `typeof` of the binding in an
  appended frame; a forged word before a script that is cut off ends in the 422. A flood through the binding: S28, with D102.
- **RF12-2.** Tests: the binding is gone on the first page and after a click; a page that leaves at every start ends in the 422 after five starts.
- **RF12-3.** `CallerScript.cs:120`: the action's token is checked before each attempt and before the start, so that no script begins after its
  action was answered as failed. Test: cancelled during `Prepare`, no start.

## S15 hand-back (2026-12-22)

- **D110.** Confirmed: `/v2` answers the object form alone; a site category beside the caller's own `includeDomains` is a 400; two categories with
  `pdf` narrow to both, with a warning; `creditsUsed` is 1 plus one per scraped page. R14, D46 and D47 are closed.
- **D111 → S28.** `ProviderQuery` gets a place for `location`, and Serper is given it (50 §6). Until then only the country counts, and the answer
  says so.

## Review of S15 (2026-12-22)

No high finding. All accepted, for S20 before its own work.

- **RS15-1.** `Infrastructure/Http/UnknownRoutes.cs:42`: a POST with a content type the route doesn't take answers 415, not 404. Test with a key.
- **RS15-2.** `Compat/Requests/CompatPlaces.cs:19`: `San Francisco, CA` is not Canada. A two-letter code counts only when it is the whole
  `location`. Test: a row for it that gives no country.
- **RS15-3.** Tests at `Searching/Providers/ProviderHttp.cs:56`: a 429 with `Retry-After` in seconds, as a date and far too large.
- **RS15-4.** `UnknownRoutes.cs:46`: a 405 names the allowed methods in `Allow`.
- **RS15-5.** `Compat/Responses/CompatSearchResults.cs:24`: a page found by two sources counts one credit, as D110 says.
- **RS15-6.** Test on `ProductionFixture`: an unknown POST under `/api` without a key is a 401.
- **RS15-7.** `Compat/Requests/CompatRefusals.cs:67`: the summary goes back to `Quote`.
- **RS15-8.** A search refuses `scrapeOptions.headers` that carry credentials (`Authorization`, `Cookie`, `Proxy-Authorization`) with a 400, on both
  facades: they would go to whatever sites the search finds. Actions are refused for the same reason. Owner call 15.
- Zero data retention in a search stores no page; the query and the addresses stay in the request log (D46), and the docs say so (S30).

## S23 hand-back and its UX review (2026-12-22)

BLOCK, two findings. A fresh builder in the same worktree fixes UX23-1 to 7 (D55: not counted against the cap), then a second UX look at what changed.

- **UX23-1, blocks.** A setting never changed before (version 0) shows the conflict with a change from elsewhere at once, not only on Save. bUnit test.
- **UX23-2, blocks.** People read "SearXNG", never `SearXng`: value, default, help and messages. What is stored and configured keeps working.
  Granted for it: `src/Crawlstone/Features/Searching/SearchOptions.cs`, `src/Crawlstone/Components/Words/EnumLabels.cs` and their tests.
- **UX23-3.** No row shows above the audit log's sticky heading.
- **UX23-4.** After "Try again" the focus stays on the page's content, whether it helped or not.
- **UX23-5.** At 390 px the copy button doesn't cover the new signing secret. If the cause is the shared `CodeBlock`:
  S25.
- **UX23-6.** Button and dialog for a secret use one verb. Other resets stay without a question: the audit log keeps the old value.
- **UX23-7.** An audit entry of something new shows its value alone, no "Before empty".
- **UX23-8.** `references.md` rests on real pages, or says which could not be opened.
- **D112 → S24.** The Test buttons for SearXNG, Brave, Serper and the LLM (60 §4.7): a test contract in Searching and in Extraction, the buttons in
  Settings. S24 runs after S13 and S14 and owns those paths for it.
- **D113 → S25.** The breadcrumb says the section's name, not "Details" (`Components/Shell/ShellLayout.razor`); jobs need the same.
- **D114.** Confirmed for S23: "Show older" instead of a virtualized list, no live updates of the audit log, `Settings/Pages` names `WebhookSecret`.

## Slice leads (2026-12-22)

- **D115.** The owner's word in the bootstrap session: many more agents, top-level ones that lead their slice with sub-agents rather than one chain. So
  every slice that can start has a lead of its own, which also has it reviewed and lands it (`ledger/LEAD.md`); one orchestrator would be the queue
  for all of them. S27, S28 and S29 are split so that most of them runs now. This replaces D109's "you alone land", for leads only.
- **D112's test buttons:** S24 waits with them until S13 and S20 have landed, since those own F:Extraction and F:Searching until then.

## S22 hand-back and its UX review (2026-12-22)

BLOCK, one finding. A fresh builder in the same worktree fixes UX22-1 to 6, then a second UX look at what changed.

- **UX22-1, blocks.** At 1024 px a key's name is readable: a minimum width and wrapping, or cards by the container's width.
- **UX22-2.** After the first key and after "I have stored it" the focus goes to the header's "Issue key".
- **UX22-3.** Once the key is copied, Escape no longer tells to copy it.
- **UX22-4.** A refused dialog puts the focus into the field that is wrong.
- **UX22-5.** At 390 px the samples can be read without scrolling sideways, where the content allows it.
- **UX22-6, from UX23-5.** At 390 px the copy button of `CodeBlock` never covers its text. S23 leaves the component alone, S25 no longer has it.
- **D116 → S28.** `Features/ApiKeys` publishes on the live feed when a key changes, whoever changes it, and seeds its own demo keys: one rotated, one
  revoked, one expired (D89).
- **D117.** Confirmed: a plain table for keys, cards on narrow screens, no end date in the dialog (owner call 16).

## First live findings (2026-12-22)

From `ledger/reports/S29A-1.md`: two ways a full page comes back empty as a success. Both accepted, both high.

- **L1 → F14,** a lead of its own: the browser reads a page before its script has written it. F14 also builds the net for both: a success without
  text, though its HTML has some, is never cached and carries a warning.
- **L2 → S28B:** the parts React streams (`S:n` into `B:n`) go back to their place before cleaning. Whether the judge should go on to the browser
  for such a page is F14's.

## S26 hand-back, and the first live findings (2026-12-22)

- **D118.** Confirmed for S26: a login that looks like an address is refused on import, the URL form works; the import's textarea is plain markup;
  words and the live topic stay in F:Proxies. No bulk removal: owner call 17.
- **L1 and L2 → F14** (strong, xhigh), after F13 and S26 have landed. Details: `reports/S29A-1.md`. Both give an empty page as a success and cache it.
  - **L1, high.** `Fetching/Browsing/PageVisit.cs`: a quiet network alone doesn't end the wait while the page came as a shell and has little text;
    the longest wait does. Test pages: content after 1.5 s and 3 s, with an image, with "Loading, please wait".
  - **L2, high.** `Fetching/Judging/`: a page with parts streamed by React (`<div hidden id="S:n">`) needs the browser. F:Content stays with S28B.
  - **The net.** In F:Scraping a 200 whose markdown is empty although its HTML isn't gets a warning and is not cached. S13 works in F:Scraping too:
    F14 changes only what this needs.
- **F14 runs already,** with a lead (`slice/F14`): one F14, not two. The two rulings above agree: S28B puts React's parts back in place for the
  markdown, F14 has the judge see such a page.
- **L3 → F14, high** (`reports/S29A-2.md`): every PDF that meets the browser comes back empty as a success, on any host that once needed it.

## UX review of S26 (2026-12-22)

BLOCK. A fresh builder in the same worktree fixes UX26-1 to 8, then a second UX look. Granted for it: `DataTable` and `DropdownMenu` in
`Components/Ui/` with their tests; S25, which also works there, takes them in when it rebases.

- **UX26-1, high.** A row menu acts on the wrong proxy when rows move under it. A row, its menu and its focus belong to an id, never to a place in the
  list, in `DataTable` itself, so that every table is safe. Test: a row sorted in above while the menu is open, then Remove and Disable.
- **UX26-2.** The edit sheet shows the result of the test just run.
- **UX26-3.** Home, End and the arrows in an open menu don't scroll the page or table.
- **UX26-4.** "Clear filters" and "Back" in the import leave the focus in the search field and the textarea.
- **UX26-5.** A menu's text starts at the left, whatever the cell around it says.
- **UX26-6.** A refused Add or Save puts the focus into the first wrong field.
- **UX26-7.** At 390 px the name gets the room the actions don't need; in the sheet the last test isn't hidden by its footer.
- **UX26-8.** Saving a proxy that was removed elsewhere says so where people look, and Test and Save are no longer offered.

## The first live look, S29A, and the first parts of S18 and S28C (2026-12-22)

Findings L1 to L21 stand in `reports/S29A.md`. L1, L2, L3: F14, above.

- **D119 → F15, Fetching, after F13 and F14.** L4: a screenshot lets fonts through as it does images. L5: a warning, and never a cached page, for a bot
  wall like those named; a consent page gets a warning alone, nothing is clicked. L9: a screenshot of a page whose consent service was blocked
  shows no blur; if that needs more than a rule in `AdHosts`, left so. L15, L16, L19, L21 as cheap as they are; L21 first proven.
- **D120 → F16, the rest, after S20 and S22.** L6: a provider that sends plain text is not stripped of tags. L7: the provider's text for a date.
  L8: a native 400 names the field, and a caller's typo is no `fail` in the log. L13, L14: warnings. L17, L18, L20.
  L10 is RS15-1, with S20.
- **L12 → S28.** 80 s after a hard kill: Wolverine's setting for dead nodes, if it can be shorter without two nodes doing one job.
- **S18, open for its part 2:** RS18-3 and RS18-5, on top of F13. **S28C:** D108's gateway case, D77 and D90 are closed.

## Second UX look at S23 (2026-12-22)

UX23-1 to 8 are closed. BLOCK, on a new finding. A small run in the same worktree fixes UX23-9 to 12. When its double click on the running app and the
bUnit tests hold, S23 lands without a third look; its code reviewer looks at the same place.

- **UX23-9, blocks.** A double click on the confirmation rotates the signing secret and never shows it, while the old one stops at once. One question
  gives one rotation, and a secret being shown is never replaced or lost. Test: two confirmations at once; the same for a secret's reset and save.
- **UX23-10.** After "I have stored it" the focus is on "Rotate secret".
- **UX23-11.** After the last "Show older" the focus is on the first entry that came.
- **UX23-12.** An unknown `area` in the address counts as no filter.

## S22 landed (2026-12-22)

UX passed on the second look. Two notes, with F16: **UX22-7**, after "Try again" the focus goes to the new "Try again", or to "Issue key" when it helped;
**UX22-8**, a rename or limit dialog whose key was revoked elsewhere leaves the focus on "Issue key" when it closes.

## Review of S22 (2026-12-22)

Four high findings, all of them a new key that is lost before anybody saw it. RS22-1 to 6 go to escalation F17 (strong, high), as soon as fewer than
three builders run here. Paths under `Features/ApiKeys/Pages/`.

- **RS22-1, high.** `RotateKeyDialog.razor`: a double click over a slow line rotates twice, and the first new key and the one in production are dead.
  Once a key was issued or rotated, its dialog changes nothing more. Test in a browser, with a delayed socket.
- **RS22-2, high.** The second click can hit "I have stored it", which appears in the same place. That button waits until a copy was tried,
  whether it worked or not.
- **RS22-3, high.** `IssueKeyDialog.razor`: the refused second submit puts the focus into a field that is gone, which can end the circuit. With RS22-1.
- **RS22-4, high.** A second Escape, or Cancel, while the change runs takes the dialog away, and the key comes to nobody. Test: hold the change back,
  close, let it go on, the key shows.
- **RS22-5.** Leaving the page, reloading or going back with a key on screen asks first. Taken as a safe default; the plan accepts a lost
  circuit alone.
- **RS22-6.** Revoke, rename and limit stay open while they run, so that a failure is told.
- **RS22-7 → F16.** `KeyLimit.cs:16`: "1,5" is refused, not read as 15.
- The same two traps (RS22-2, RS22-4) were sent to the running fixes of S23, for the signing secret.

## S26 and S23 handed back again (2026-12-22)

- UX26-1 to 8 and UX23-9 to 12 are fixed, the forms of RS22-2 and RS22-4 for the signing secret too. S26 waits for its second UX look.
- **D121.** This replaces the last part of D114: `Features/Settings` names no feature above it (S28A's `FeatureLayerTests` is right). Settings gets a contract
  for rotating a secret, `WebhookSecret` implements it, Jobs registers it. A small run in S23's worktree does it once F13 has landed; no exemption
  in the test. **UX23-13** goes with it: leaving the page with a new signing secret on screen asks first, as RS22-5.
- **D122.** Since S27A the image has Chrome 159: `CHROME_PATH=/opt/pw-browsers/chromium`. This closes D70.

## F13 hand-back (2026-12-22)

- D107 is closed: the job's own end overwrote the test's patch, and Crawlstone can't lose a write to a job. The sweep's deleted deliveries that came back are
  fixed. RS19-1 to 8, RF12-2 and RF12-3 are done. RF12-1: the binding can't be reached from a child frame, seen in Chrome 158 and 159; tests stay.
- **D123.** Confirmed: `www.` counts as the same site for actions. Owner calls 20 and 21 for the other two defaults.
- **D124 → S28.** A crawl says in a warning how many off-site pages were read without their actions. After a click or a script a page that leaves by
  itself takes later typing along: into the docs (S30), with D102. `PageFetcherTests.Given_A_Site_That_Never_Answers...` was red twice under load.

## Second UX look at S26 (2026-12-22)

UX26-1 to 8 are closed. BLOCK, on a new crash. A small run in the same worktree fixes UX26-9 and 10; when its double clicks on the running app and the
bUnit tests hold, S26 lands without a third look.

- **UX26-9, high.** A double click on "Add proxy", or Escape while the answer is on its way, ends the page: the focus goes to a field that is gone. Once
  a sheet has closed or its save has succeeded, nothing more is sent and nothing focused. Test: a second save, and an answer after the sheet closed.
- **UX26-10.** A double click on "Import" imports once. The same check for Test, Save, Disable and Remove.
- **D125 → S28.** The third page in a row that breaks on a double click (S22, S23, S26). S28 makes it the components' matter: a button or form whose
  action runs or has succeeded starts it no second time, and a focus on an element that is gone never ends the circuit. With a convention test.
- **S26 landed.** Its last run leaves two more for D125: `DropdownMenu.razor.cs:243`, End in a row's menu while the table scrolls the row away focuses an
  element that is gone (logged, over a slow line); a row menu's Test takes a double click twice. And for S28: over a slow line "Clear filters" can
  leave the old text in the search field.

## Reports of the leads: F17, S28A, first parts of S13, S20, S24, S27A (2026-12-22)

- **F17 closes RS22-1 to 6.** Open → S28C, which owns `Features/ApiKeys` without its pages: when something throws after the save went through, the key
  is read back by its hash and returned, or a key exists that nobody has.
- **D126 → S28.** One place in `Components/` for a secret that is shown once: the rules of `KeyDialogBase` and `KeySecret`, used by S23's `NewSecret` too.
- **SA-1, low → F15** (`reports/S28A.md`, Fetching/Browsing), unless F14 has taken it.
- **D125 also covers** a double click on a `DropdownMenu` entry over a slow line, seen by S24.
- **→ S28, small:** `NJsonSchema` is referenced and unused; `DurationOf` stands twice; "Check the search settings." repeats its heading; a progress
  contract in `IScraper` instead of `FetchWatch` reading spans, if it stays cheap.
- Confirmed: the schema check of S13 instead of NJsonSchema, Markdig for the playground.

## S23 landed (2026-12-22)

D121 and UX23-13 are done, without an exemption in `FeatureLayerTests`. The note that holds a person on the page had no UX look: S28 looks at it when it
builds D126.

## Review of F13 (2026-12-22)

RS19-1 is not closed: a usual login can still type its password into another site. RS13-1 to 3 go to escalation F18 (strong, xhigh), the first launch after
21:00 UTC, since the owner wants no new slice before. Paths under `Features/Fetching/Browsing/`. This replaces the second sentence of D124.

- **RS13-1, high.** `ActionRunner.cs:247,295`: any click lifts the bounds for good, also one that only puts the cursor into a field. They are lifted only
  when the click or key itself began to load a page. Test: click a field, the page leaves by itself, the next typing and click record nothing there.
- **RS13-2.** `ActionRunner.cs:282`: a text with a line break is typed under the hold up to its first break, then checked, and only then goes on. Test: 100
  letters and a line break on a page that leaves at a key.
- **RS13-3.** `ActionRunner.cs:358,137`: a script that began to load another page and is cut off at its deadline ends as a failure, not as a success
  that says it didn't run. Test: a script that leaves for a held address and never ends.
- Also in F18: a frame of another origin and a pop-up while text is typed, with a test for each, whatever comes out.

## Review of S26 (2026-12-22)

No high finding. All accepted, for F20 after 21:00 UTC. Paths under `Features/Proxies/`.

- **RS26-1.** `Pages/ProxyImporter.razor.cs:127`: a preview of a closed import never reaches the next one, and what was pasted, passwords included, is let go
  when the sheet closes. Test: the preview held back, closed, opened again.
- **RS26-2.** `Pages/ProxyEditor.razor.cs:195`: a proxy changed by somebody else while the sheet is open says so and keeps the input; saving over it takes a
  second, deliberate press, as settings do. Test: the host changes under the sheet, a submit asks for nothing yet.
- **RS26-3.** `ProxyEditor.razor.cs:234`, `ProxiesPage.razor.cs:251,304`: an unexpected failure is logged by its type, and told in a toast when the sheet is gone.
- **RS26-4.** `ProxiesPage.razor.cs:288`: the end of one removal doesn't close another proxy's question.
- **RS26-5.** `Importing/ProxyList.cs:33`: a line over 2,000 characters is refused before any pattern reads it. Test: 2 MB of `:[` ends at once.
- **RS26-6.** A script in `tools/qa` for the focus of a moved and a removed row, and End in a row's menu; with D125.

## Review of S23 (2026-12-22)

RS23-1, 2 and 5 go to escalation F19 (strong, high), the others to F20 with RS26-1 to 6. Both after 21:00 UTC. Paths under `Features/`.

- **RS23-1, high.** `Settings/Pages/SettingRow.razor.cs:237,177`: a rotation or a secret's reset is sent with the version of the moment it is confirmed, so it
  silently kills what somebody else rotated while the question was open. The version of the opened question counts. Test for both: a newer version
  arrives under the question, the confirmation is a conflict. `StubSettingsEditor` records the version it is given.
- **RS23-2.** `SettingRow.razor.cs:88`: whoever has a new secret on screen is told there when somebody replaced it meanwhile.
- **RS23-5.** `SettingRow.razor.cs:186`: after a refused or failed "Save over it" the conflict stays on screen, and the button keeps its name.
- **RS23-3 → F20.** `Audit/AuditLog.cs`: "Who: Crawlstone" also finds the entries without an actor.
- **RS23-4 → F20.** `Audit/Pages/AuditLogPage.razor.cs:122`: a failing list of names neither holds back nor marks the entries as failed.

## Left open by F19 (2026-12-22)

- **F19-1 → S28C, before its other work.** `ApiKeyAdministration.RotateAsync` takes no expected version: two people who rotate one API key end each
  other's new secret, the class F19 closed for the signing secret. Details: `reports/F19.md`.

## The last stretch in parallel (2026-12-22, 21:10 UTC)

- **D127.** S28, S29 and S30 are split once more: S28D and S28E take the rulings that wait for S28, S29B looks at what is new while they work, S30A writes
  the handover. What runs alone at the end shrinks to checks. S28C lands its last part (D20, D72) before F20, since it is built already.
- **D128.** The second live look's first part (`reports/S29B-1.md`), all accepted, high: M1 to M3 → F21 with the lead of S28B, M4 → F22 with the lead of F14,
  since both still have their real pages to compare with.

## Reports of the leads, read together (2026-12-22, 21:35 UTC)

S13, S18, S20, S24, S25, S27A, S27B, S28B, S28C-2, S28C-3, F14, F16, F19. Their deviations are confirmed, their owner calls are 24 to 35. What they left
open and nobody owned:

- **D129 → S28D.** The request log goes blank after End twice, as any table without a stated total (`reports/S25.md`, "Left open"): cured in the
  component, not by counting the log. Also: the log page shows `Tokens` (S13); `PlaceholderPage` with its test and mentions goes; `/settings`
  names its section in the trail; one set of words for durations; `BrowserEcho` and `BeSeenAsync` become one with D126 (F19); the flaky
  `IssueKeyDialogTests.Given_The_First_Key_Was_Stored_Focus_Goes_To_The_Header_Button` (a third of the runs of its class).
- **D130 → S28E.** `POST /api/v1/crawls` gets a `RequestSizeLimit` as the batch has one (F16). `?limit=ten` on a native list tells what is wrong, if cheap.
- **D131 → F15.** `NavigationFailures.cs`: no browser code (`ERR_...`) in the message (S25). Walls that answer 200 with "checking your browser" count as L5 (S28B).
- **D132 → S30A.** Plan 30 §4 without SmartReader, §5 with Unicode `sup` and `sub` (S28B). `Crawlstone__PublicUrl` is a step of the handover: without it
  webhooks carry paths instead of links to screenshots.
- **Left, with the reason in the reports:** titles of a map are the first link's text; cached pages give no titles; `9/1/2025` in a hit reads as September 1st; scrolling back in a
  crawl of over 2,000 pages reads small parts; PDF tables without rules stay text; warnings of the playground name settings without a link.
- **Closed since:** the guide on index builds (S28C-2), `unavailable` in 10 §1.1 (S27B), `extract.llm` (S27B), RS20-6 and L18 are S28E's by its row.
- Owner call 20 stood twice: the consent pages are 23 now.

## Outreach's SDK against Crawlstone (2026-12-22)

- `reports/S29B-2.md`: **O1 and O4 → S28E, first** (told already). O5 is owner call 18. O2 (credits count lower than Firecrawl's) and O3 (the SDK hides the
  warnings of search and map) stay as they are; O2 is an owner call.

## S30A landed (2026-12-22, 21:55 UTC)

- Confirmed: its deviations and the rehearsal with a real Authentik; HO-1 is fixed. Its list "For S30" stands in `reports/S30A.md`.
- **HO-2 → F23.** `--seed-demo=true` as the last switch ends Crawlstone with code 1 and no word.
- **Flakes → S28C,** red once beside a second stack:
  `LiveTableTests.Given_An_Update_During_A_Read_The_Rows_Get_Another`,
  `ProxyLoginsTests.Given_A_Yes_While_The_Tunnel_Is_Tried_The_Password_Is_Sent_And_The_Page_Comes`.
- S28C-4 and S28C-5: D20, D72 and the tests that measured the clock are closed. Owner calls 36 to 38 are new.

## F20 landed (2026-12-22, 21:55 UTC)

- RS26-1 to 5, RS23-3 and 4 are closed. **RS26-6 → S28D, with D125:** End right after Enter on a row's menu, before the menu has the focus, scrolls the
  row away; `tools/qa/proxies.js` shows it (13 of 14 checks), and D125 is done when all 14 hold.
- Enabling, disabling and removing a proxy ask for no version: left so, each says what it does and ends the same either way.
- F:Proxies and F:Audit are free: their pages for S28D, the tests of F:Proxies for S28E.

## The second live look's end (2026-12-22)

- `reports/S29B.md`, all accepted and all with a lead: M4 to M6 → F22, U1, U5, U6 → F25, U2, U12, U14 → F24, U3 → S28D (D129), U4, U7 to U11 and U13 → F26,
  OP-1 to OP-11 → F23, O3 stays. **Owner call:** may Chrome fetch a robots.txt that a firewall refuses to HTTP? Default: no, the answer says who refused.
- O1 and O4 are closed (`reports/S28E-1.md`). The owner call on robots.txt is 40.
- **D133, how, for the leads above.** U1: a secret Crawlstone makes itself has no "Reset to default", only "Rotate"; a missing one doesn't use up the tries of a
  delivery, and is told as missing. U2: circuits close when the stop begins; a running request still gets its grace. U3: one End is enough, and Home
  doesn't bring the log back. U4: a click anywhere on a row, except on its buttons, links and selected text.
- **S29** runs `Crawlstone.Tests.Live.*` with `CRAWLSTONE_LIVE=1`: the two cases of homepages are red until F21 lands.

## F23 landed, F15's first part (2026-12-22, 22:40 UTC)

- OP-1 to OP-11 are closed; the handover's word on the certificate is right. L4, L5, L9, SA-1 and D131 are closed, L21 is no defect. L9 is not proven on a live
  site: S29 looks at golem.de. F15 goes on with L15, L16, L19 and D102, after F18.
- **HO-2 → F24.** Still there after F23, tried on `f4de54d8`: `dotnet Crawlstone.dll --seed-demo=true` ends with code 1 and no word. `CrawlstoneStart.RunAsync` hands any
  argument to JasperFx; a switch alone (`--...`) should start the host. Test: a start with only a switch.

## F26 landed (2026-12-22, 22:50 UTC)

- U4, U7 to U11 and U13 are closed. Options of a request cut at 4,096 characters stay one line: left so.
- **HO-2 is closed** by F23 (`5eeec473`), not F24: tried on `7a7d2f29`, a start with `--seed-demo=true` alone is healthy, writes 2,000 requests and ends with 0.
- **Flake → F15,** red once under load: `BrowserScreenshotTests.Given_A_Page_That_Leaves_While_Its_Font_Is_Awaited_There_Is_A_Pdf`, "Printing failed".

## F24 landed, S28E's second part (2026-12-22, 22:58 UTC)

- U2, U12 and U14 are closed; RS20-6, D124 and the size of a crawl's body (D130) too. S28E goes on, `?limit=ten` among
  it.
- Confirmed: pages completed before `JobPage.Place` have none, since no Crawlstone is deployed yet.
- **→ S28, a UX look** at "Crawlstone is restarting" (F24), which had none.
- **→ S30.** 10 §2.2 and §5.2 say "in order of discovery" of all lists and lack `warnings`; the handover's "no warning says so yet" about actions
  is out of date (S28E-2). Owner calls 43 to 45.
- Seen by three slices now: "Printing failed" of the PDF test, with F15, and `ProxyLoginsTests...Password_Is_Sent...`, with S28C.

## F25 landed, F22's first part (2026-12-22, 23:16 UTC)

- U1, U5, U6 and M4 are closed. F22 goes on with M5, M6 and a look at the last fix of its third review.
- **→ S28, small, from F25's UX look:** without a secret the rotate dialog says "The old secret stops at once."; "Next try: Shortly" and "Not tried yet" beside
  an event that waits for a secret; "changed it after you" beside "Changed just now by"; a refused save by Enter that loses the focus, if it is proven.
  The warning that moves the buttons by 48 px: left so.

## F21 landed (2026-12-22, 23:22 UTC)

- M1 to M3 are closed. `LivePageTests.Given_A_Homepage_Its_Own_Text_Is_Not_Left_Out` with `CRAWLSTONE_LIVE=1` on `72eff21b`: 2 of 2 green on wienerberger.at and
  meta.discourse.org, so S29 finds no known red live test any more.
- Left so: sliders whose headlines stand in `li > a > figure`, doubled numbers of paragraphs on ris.bka.gv.at, a shop's menu on a page with little text.
- **→ S30.** 30 §4 describes the old rule for the main content; the new one stands in `reports/F21.md`, "The class".

## S28C landed, S28E's third part (2026-12-22, 23:30 UTC)

- D20, D72, D77, D90, D95 and D108 are closed, `PathPatternsTests` without a known cause: whoever sees it red keeps the message. The suite's 5 minutes
  (70 §9) are given up: owner call 50.
- The model stands outside a job's worker; `NJsonSchema` is gone. S28E goes on with D60, D111, L12, L18 and
  `?limit=ten`.
- **The PDF test, F15:** S28C's reading is that the wait for fonts ends because the page leaves, and Chrome prints in that moment; `PagePrinter` could ask once more.
- **→ S28, small:** `AuditProjection.InMicroseconds` has a twin in `PostgresTime`; the six real seconds in
  `ActionsRunOnceTests.Given_No_Time_Left_After_The_Form...` and its twin in `ErrorContractTests`.
- **→ S30.** 30 §8 names `NJsonSchema`, 40 §2 lacks the places of the model, 70 §9 the time of the suite.

## F22 landed, F15's second part (2026-12-22, 23:52 UTC)

- M4 to M6 are closed, and so is "Printing failed": it was a fault of the product, `PagePrinter` prints the page that came. Of the findings of S29B that need
  code, only U3 (the blank request log, S28D) is still open. The full suite on `e552a0a3` with F22 was green: 6,708 tests, 21 skipped.
- Left so: a half-written Next.js page, whose data are strings within strings, passes as whole. None was seen; S29 keeps an eye on it.

## F27 landed (2026-12-22, 23:50 UTC)

- D124 shows in the dashboard. Left so: the job's page doesn't list the pages read without actions, the sheet of each says it.

## F18 landed, S28E's fourth part (2026-12-23, 00:25 UTC)

- RS13-1 to 3 are closed, with prefetched pages and frames of other sites. F15 can finish: L15, L16, L19, D102.
- **D60 is closed, and it found a high one:** requests to https sites went in the clear behind a proxy reached over TLS, with the caller's `Authorization` and
  `Cookie`. Fixed, tested at the bytes, reviewed: no second way. S28E goes on with D111, L12, L18 and `?limit=ten`.
- **→ S28.** A page cut short hangs to its timeout in one of ten runs with actions (F18, seventh look), older than F18: find the cause. Red once under load:
  `ScrapeSecrecyTests...Type_A_Secret...`, a script that ran into its 5 s.
- **→ S29.** Each origin has a Chrome process of its own since F18: measure the memory in the built image, with pages full of frames, against the 4 GB
  the guide asks for, and correct the guide if it isn't enough.
- **→ S30.** Owner calls 53 and 54 stand in the handover beside "Actions that send something".

## F15 landed (2026-12-23, 00:40 UTC)

- L15, L16, L19 and D102 are closed, and with them the first live look but for L12 and L18, which S28E has. The suite was green on F18 and F15: 6,856 tests.
- **→ S28, together with F18's page that hangs in one of ten runs:** where a page's own script leaves for an address that never answers, Chrome runs no script
  on the old page and the read hangs to the caller's timeout (`reports/F15.md`, Reviews). Likely one cause; both need a test.
- **→ S28, a read** of the joint of `PageRefresh` and `PageWork`, solved in a rebase and seen by no reviewer.
- **→ S30.** 20 §7: the refresh and the limits of a flood; for users: `return` in a script, what an error tells, and that Chrome can send a script's POST again.

## S28E landed (2026-12-23, 01:05 UTC)

- D60, D111, D124, D130, L12, L18, RS20-6 and the flakes of its row are closed. The first live look is closed as a
  whole.
- **D134.** A job goes on about 10 s after a hard kill in the same container, about 80 s in a new one: confirmed, nothing is lost either way
  (`docs/operations.md` says it). S29 tries it in the built image, with an out-of-memory kill.
- Not done, confirmed: the progress contract in place of `FetchWatch`.
- **→ S30.** 50 §2 and §6 are out of date (D111), 40 has the ten seconds after a kill to add.
- **D135, F28.** The hanging page leaves S28 and is built at once, in slot 1: no path of S28D's. A reviewer reads the joint of `PageRefresh` and
  `PageWork` beside it.

## Review of the joint of F15 and F22 (2026-12-23)

Read, not run. All accepted, for F28, which has the paths (`src/Crawlstone/Features/Fetching/Browsing/`). RJ-1 to 4 have one cause: `PageVisit.cs:124` settles first and then
hands `PageRefresh` whatever page is current by then. Each gets its test; what can't be made red is told so in the report.

- **RJ-1, high.** A refresh of 0 s to a silent address: the first settle's read blocks on the navigation, `stopLoading` is never reached, the fetch times out.
  Test: `0;url=/next` that never comes.
- **RJ-2, medium.** A refresh of 0 s whose next page answers late: the clock isn't reset, an app there comes back empty. Test: `/app` after 4.5 s, its text 1.5 s later.
- **RJ-3, medium.** A refresh of 0 s to a 204 or a file is over before it is looked for: up to 8 s of waiting, or a whole page marked unfinished.
- **RJ-4, low.** After a 0 s refresh the second page's refresh is followed too; only the first counts, as over HTTP.
- **RJ-5, low.** The second settle ignores what is left of the caller's time.
- **RJ-6, low.** A load that hangs past the wait leaves a refresh armed, and the page that only redirects is read as finished and cached.
- **RJ-7, low, from F22.** `PageVisit.cs:170`: with actions a page cut short loses its mark.
- Checked and right: scripts run once at most, a stopped refresh stays unfinished, robots on a new origin, nothing unfinished is cached.

## F28 landed (2026-12-23, 04:05 UTC)

- The page that hangs is explained and fixed: an answer that breaks off never tells Chrome's `DOMContentLoaded`, and a page on its way to a silent address
  answers no call. RJ-1 to RJ-7 are closed, each red before. The two lines in `PageFetcher.cs` are confirmed.
- **→ S28, first:** two tests that depend on the folder they are built in, since `TestFaker` seeds with a path.
  `PageSourceTests.Given_A_Caller_That_Leaves_Nobody_Waits_For_A_Last_Word` hangs without an end when its title isn't ASCII;
  `ConsentPageTests.Given_A_Chapter_About_Consent_Behind_A_Redirect_It_Is_A_Page` is red when its article is short. The seed must not hold a path.
- **→ S28.** A caller's header that isn't ASCII is told as "The connection ended": a 400 that names the header, on both facades.
- **→ S30.** 20 §7: the limits of `reports/F28.md`, and that the wait for `DOMContentLoaded` has an end.

## Review of F28 (2026-12-23)

No high finding. All accepted, for F29, local, beside S28D, whose paths it doesn't touch. Under `Features/Fetching/Browsing/`. F29 also takes the two tests and the header that
"F28 landed" gave to S28.

- **RF28-1.** `PageRecall.cs:38`: a page's own redirect is not stopped while a selector the caller waits for is pending. Tests: `waitForSelector`, 60 s, the target
  answers at 35 s; a first `wait` for a selector, the target at 20 s.
- **RF28-2.** `PageVisit.cs:79`: the time spent waiting for a place in the pool comes off before the patience is reckoned. Test: one place, held for two thirds of
  the timeout, then a body that stalls.
- **RF28-3.** `PagePatience.cs:20`, `PageScripts.cs:23`: during an action the patience is half of the request's time, not of the action's 30 s, as far as the action's own limit
  allows, and a page taken early because of that limit is not taken for good. Test: a click to a page that streams for 18 s, timeout 120 s, comes whole.
- **RF28-4.** `PageVisit.cs:358`: a tunnel or proxy error is no broken-off answer. **RF28-5.** `PageRecall.cs:45`: a page that commits just before the stop is not told as "the page
  before it", and an old text never gets the next page's status. **RF28-6.** `PageVisit.cs:280`: `ReachedAsync` ends with the page or the patience. **RF28-7.**
  `PageRefresh.cs:39`: a refresh of 0 s to `#x` or `tel:` ends the wait at once.
- A last click that redirects after a `fetch` can be stopped after half of the time: within owner call 59, left so.

## S28D landed (2026-12-23, 05:25 UTC)

- D116, D125, D126, D129, U3 and RS26-6 are closed. All findings of S29B are closed. Its deviations are confirmed, its low points under "Left open" stay as they are but for
  those below. "Crawlstone is restarting" had its look.

## What S28 takes (D136)

All that is still open for it, so that nobody collects it again; every older "→ S28" is closed or stands here.

1. **The memory of the suite, first:** the test host grows to 9.8 GB and is killed. Find what the hosts of ended classes keep. If the product keeps it (a singleton, a timer, a static
   list, Chrome's processes), it is a leak in production too and counts as high; if the tests do, cure it there. Then what the review of F29 leaves.
2. From S28D: the fix for `/settings` and `/api-keys?action=issue` (`4a5d0529`, `99c768af`) had no second review; a rename, limit or revoke of a key that fails after Back isn't told.
3. From F25's look, where S28D has not changed it: without a secret the rotate dialog says "The old secret stops at once."; "Next try: Shortly" and "Not tried yet"
   beside an event that waits for a secret; "changed it after you" beside "Changed just now by"; a refused save by Enter that loses the focus.
4. Flakes: `PageRefreshTests.Given_A_Refresh_Of_Megabytes_It_Is_Left_In_The_Page` (red twice), `LateContentTests.Given_A_Menu_Beside_A_Short_Finished_Part_It_Is_Not_Waited_For`,
   `ScrapeSecrecyTests...Type_A_Secret...`, `LiveTableTests.Given_A_Scroll_During_A_Read_The_Rows_Now_Shown_Are_Read_Too`, the six real seconds in
   `ActionsRunOnceTests.Given_No_Time_Left_After_The_Form...` and its twin in `ErrorContractTests`.
5. `AuditProjection.InMicroseconds` has a twin in `PostgresTime`.
7. RF30-1 to RF30-3 ("Review of F30").
8. F31-A to F31-C ("F31 landed").
9. The six real seconds in `Contract/ErrorContractTests` ("S28F landed").
10. `SentNames.Of` calls `CallerNames.Told` ("F32 landed").
11. RF32-1 to RF32-3 ("Review of F32").
6. The gate: three whole suites in a row, green, on the last commit; every row of 70 §6 and §7 has its test; every finding of this file has a fix or a reason.

## F29 landed (2026-12-23, 06:35 UTC)

- RF28-1 to RF28-6 are fixed, RF28-7 can't be reproduced and has two tests. Tests draw the same data in every folder. A refused header is named.
- Confirmed: four fifths of the time instead of half where the caller waits for an element or an action runs (owner call 59).
- **→ S30.** 20 §7: the shares of `reports/F29.md`.

## Review of F29 (2026-12-23)

Read, not run. All accepted, for F30 (escalated, before S28). Each red first.

- **RF29-1, high,** older than F29. `Scraping/Requests/LoggedOptions.cs:16`: header names go into the request log whole, and `Scraper.cs:79` and `Searcher.cs:21` describe a request
  before they check it. `{"Authorization: Bearer x":""}` gets its 400, and the log keeps `x`. Names are cut as in the answer; two may be cut alike. Test on both routes, on the stored options.
- **RF29-4, low, with it.** `HeaderRules.cs:45`: the cut ends at the first character no header name may hold, and at `=`. A name that looks like a secret as a whole can't be told apart: left.
- **RF29-2.** `Browsing/PagePatience.cs:60`: a pending `waitForMs` comes off the time a page has, or the selector's four fifths run into the caller's timeout.
- **RF29-3.** `Browsing/PageVisit.cs:122`: the caller waits for an element while any action not yet done has a selector, not only the first one.
- **RF29-5, low.** RF28-5 gets a test through `PageVisit`. **RF29-6, low.** `PageVisit.cs:280`: a page that still moves after three looks is unfinished, so its text never
  gets cached with another page's status. **RF29-7, low.** `PageRecallTests.cs:63` looks at `Ct`; `BrowserFailureTests` waits for `/silent` to be asked for before it ends Chrome.

## F30 landed (2026-12-23, 08:55 UTC)

- RF29-1 to RF29-7 are closed. Confirmed: `wait` actions count like `waitForMs`; a page that leaves by itself keeps half of the whole time, at most four fifths of what
  the waits leave; a key pressed that is no key name is redacted in the log.
- What it saw in paths it didn't own, all accepted, for **F31** (escalated, before S28), each red first and proven on the stored record:
  - **F30-A, high.** `Compat/Requests/CompatJson.cs:33`: a header line as a name with a value of the wrong kind leaves the secret in the stored `ErrorMessage` (`/v2/search`, `/v2/crawl`).
  - **F30-B, medium.** `CompatSearchMapper.cs:180` and `:195`: an unknown field is named whole in the stored `Warnings`.
  - **F30-C, low.** `Searching/LoggedSearch.cs`: `includeDomains: ["anna:x@host"]` keeps `x`.
- **→ S30.** 20 §7: the shares of `reports/F30.md`, which replace those of `reports/F29.md` where they differ.

## Review of F30 (2026-12-23)

Read, not run. No high or medium finding. All three accepted, for S28 (item 7 of "What S28 takes").

- **RF30-1, low.** `Browsing/PageVisit.cs:189`, `:215`: once a page went to another site no action runs any more, so the callers' waits stop counting there. Test: another site's
  page, a long `wait`, a slow third page arrives.
- **RF30-2, low.** `Browsing/ActionRunner.cs:121`: no test sees that an action already done stops counting. Test through the runner: timeout 16 s, `wait` 9 s, `scrape`, the page
  leaves at 10 s for one that answers 1.5 s later.
- **RF30-3, low.** `Gateway/GatewayConnection.cs:61`: a chunked body isn't read before the 407. Read it until the client ends, within the same limit; the 10 MB test sent chunked.

## The suite's memory, and S28 in parts (2026-12-23)

`reports/S28-memory.md`: the tests keep it; one host under six rounds of load stays at 39 to 43 MB of live heap, so no leak in production was found.

- **SM-1.** Ended hosts hang on the 100 ms timer that ASP.NET's `RateLimitingMiddleware` never disposes, through the ExecutionContext its start captured. **Cured in the tests:** a host is
  started so that the timer captures nothing of its fixture. Rejected: a middleware of our own in `HttpRegistration.cs`, since production has one such timer per process, and a
  limiter that guards the API isn't swapped, nor its metrics given up, for the tests' sake. If the tests can't cure it, SM-2 and SM-3 alone must do, and the rest is written down.
- **SM-2.** The failed starts of `WrongSettingTests` are disposed. **SM-3.** The hostile documents are written in blocks, not built as strings.
- S28 in parts: **S28F** takes items 1, 4, 5 and 7 of "What S28 takes", beside F31; **S28G** items 2 and 3 (UI), after it; **S28** itself what then is open, and the gate, alone.

## F31 landed (2026-12-23)

- F30-A to F30-C are closed, and wider: webhook headers, sent words as format, action, parser, source or category, `tbs`, country and language of a search on `/v2`.
- Confirmed: told names end after 50 characters; a name with dots is told without quotes; the texts kept by design stay (query, location, map search, path patterns, selectors, D102).
- Holes it saw elsewhere, accepted, for S28 (item 8 of "What S28 takes"), each red first on the stored record, cut with `HeaderRules.Quoted`:
  - **F31-A, medium.** `Extraction/Schemas/SchemaRules.cs:151`: property names of a refused schema stand in the stored `ErrorMessage`.
  - **F31-B, low.** `Scraping/Requests/LoggedOptions.cs`: `country` and `languages` that are none are stored as sent, natively.
  - **F31-C, low.** `Infrastructure/Http/BodyMistakes.cs`, `Join`: whole names in native answers, not stored.
- **F31-D.** `VisitsTests.Given_A_Start_That_May_Have_Ended_Crawlstone_Only_Its_First_Sitemap_File_Goes_Alone` is red under load; for S28F.

## Review of F31, and the second review of S28D's two commits (2026-12-23)

Read, not run. F31: no finding. `4a5d0529` and `99c768af`: no high or medium finding; two low ones, accepted, for S28G, told to it while it runs.

- **RF31-1.** `SettingsPageTests.cs:63`: no test sees that the step from `/settings` replaces the history entry. **RF31-2.** `SettingsPage.razor.cs:99-102`: a search typed right after
  the field was cleared is lost when the browser answers late. Test with `SlowNavigation`.

## S28F landed (2026-12-23)

- SM-1 to SM-3, RF30-1 to RF30-3, the flakes of item 4, F31-D and item 5 are closed. **The whole suite runs in one process again:** 7371 tests, 0 failed, 987 s, 4.5 GB at its peak.
- Confirmed: `RateLimiterEnd` disposes the limiter with its host through private fields, since the timer holds the limiter itself, captured context or not; a renamed field fails loudly.
  Every test host starts through `TestHost`, held by a convention. The product is untouched, as ruled.
- **→ S28,** item 9: the six real seconds in `Contract/ErrorContractTests`, whose twin in `ActionsRunOnceTests` now ends on a clock of the test.
- Left: 10 s for a client that never ends a refused chunked body, the limit the connection's head has too.

## UX review of S28G: BLOCK (2026-12-23)

`docs/qa/S28G/README.md`. A fresh builder takes these in the slice's worktree, then a second look at them, then it
lands.

- **UX28G-1, blocks.** The rotate dialog says "There is no secret yet" where one exists that Crawlstone can't read. It says which of the two it is.
- **UX28G-2, blocks,** older than the slice. Sidebar "Settings", then typing at once: the step to the first section takes the focus to the heading and most letters are lost. That step moves
  no focus and loses no letter; tested with a slow browser.
- **UX28G-3, medium, accepted.** A secret saved with 75 ms or more on the line leaves the focus on the page's `div` instead of "Replace".
- **UX28G-4, low, accepted.** A secret another tab rotated is told as "changed it after you" like a replaced one.
- Left: 54 Tabs to a toast on Jobs, since it is told to a screen reader at once and stays until dismissed; the empty "Next try" beside an event that waits for a secret, and up to a
  minute of old words after a secret came or went, since both follow the stored event.

## Review of S28F (2026-12-23)

Read, not run. No high finding. All accepted, for **F32** (risky), beside S28G, together with items 8 and 9 of "What S28 takes".

- **RS28F-1, medium.** `LateContentTests.cs:240`: the late write went from 3 s to 60 s, so the test no longer sees a wait past the caller's timeout. **RS28F-2, medium.** The same file
  `:133`, `:188`, `:347`: 26 cases can't fail when `PageVisit` waits for a finished page. Both get a limit on the load itself; red with `patience.Longest` dropped, and with `EnoughText` 2,000.
- **RS28F-3, low.** `PageVisit.cs:191`, `:217`: once no action will run, the actions' waits are cleared, or they count again when the page comes home during the read.
- **RS28F-4, low.** `PageWay.cs:77`: a trip home that brought nothing (204, a download) ends; tests for a trip under way and one that stayed.
- **RS28F-5, taken as a defect,** no owner call: `PagePatience.cs:30`. A sign-in of several hops keeps the caller's element, with its four fifths, while the way home is still open; only the
  actions' own waits stop counting. Before S28F it was waited for.
- **RS28F-6, low.** `ConventionViolations.cs:32` also sees `WebApplicationFactory<` and `new AlbaHost`.

## F32 landed (2026-12-23)

- RS28F-1 to RS28F-6, F31-A to F31-C and the six real seconds of `ErrorContractTests` are closed (items 8 and 9 of "What S28 takes"). F31-A was wider: a refused schema stood whole in
  the stored options, it is "redacted" there now.
- Confirmed: the one cut of a told name is `Infrastructure/Http/CallerNames`; natively 50 characters too; RS28F-2 is proven by breaking the wait itself, since `EnoughText` 2,000 waits
  for nothing. Left: a page that comes home late can have too little time for a long `wait` and end in a 408, as the caller gave the time.
- **→ S28,** item 10: `Compat/Requests/SentNames.Of` calls `CallerNames.Told` instead of repeating it.
- **→ S30.** 20 §7: the shares of `reports/F32.md` count, over those of F29 and F30.

## Review of F32 (2026-12-23)

Read, not run. No high or medium finding. Three low ones, for S28 (item 11 of "What S28 takes").

- **RF32-1.** `PagePatience.cs:33`, `PageRecall.cs:49`: waits longer than the time left on the way home stop that way at once, and the answer is a 200 with the page before it and two
  warnings, not the 408 noted under "F32 landed". Kept: such waits can't be met, and a page with a warning says more than a 408. A row in `PagePatienceTests` pins it.
- **RF32-2.** `Fetching/CLAUDE.md` says the fetcher runs on real time in host tests; the contract collection has a clock of its own that only one test moves. The one test gets its own
  host if that is cheap, or else the file says so.
- **RF32-3.** `BodyMistakes.cs:239`: a native field whose name can't be told at all (`" url"`, `"Öl"`) is told as `…`, and two of them share one key. It is told as a field whose name can't
  be repeated, each with a key of its own. Test in `JsonBodyTests`.

## S28 landed, without its gate (2026-12-23)

- Items 10 and 11 are closed. Every row of 70 §6 and §7 has a test that fails without its rule; five were narrow or hollow. 461 marks of this file were looked up: no high or medium finding is
  open. The 21 skipped tests are the live ones behind `CRAWLSTONE_LIVE=1`, for S29.
- Two defects found and fixed: a page that reloads itself at 0 s failed in the browser, it is followed once and then read; a map out of time blamed its sitemaps.
- **D24 is closed:** no limit per address for requests without a valid key. A mistyped key fails by its checksum, a forged one costs one indexed read; a flood is Traefik's matter.
- Confirmed as left: a refresh of 0 s to `about:blank` or `ws://` in the browser; a page that reloads until an element is there is read after its second visit; `…` for a name that can't be told
  in the facade; pages fetched twice after a node paused for 100 s; RS18-12, RS18-13, F27's list, S25's small parts of a long crawl.
- **→ S29.** Chrome's memory with a process per origin in the built image; the suite with the outbound network cut (70 §10.1), in a container without a way out.
- **The gate** (three whole suites in a row, green, on the last commit) follows once S28G has landed; the orchestrator runs it.

## S28G landed (2026-12-23)

- Items 2 and 3 of "What S28 takes", RF31-1, RF31-2 and UX28G-1 to 4 are closed; the second UX look passed over all sidebar pages. `HeadingFocus` replaces Blazor's `FocusOnNavigate`.
- Of the second look: after `?action=issue` and Escape the focus is sometimes on the body instead of the heading: **UX28G-5, low,** for whoever takes the code review's findings. "Not set" beside
  "Must be entered again" on an unreadable secret is left: both are true.

## Review of S28 (2026-12-23)

Read, not run. No high finding. All accepted, for **F33** (escalated defect), before the gate.

- **RS28-1, RS28-2, medium; RS28-3.** `PageWay.cs:240-247`: "followed once" holds once per visit, not per page, so the next page's cookie reload is stopped; a waiting page that needs three
  visits is taken as finished at the second, and can be cached; two addresses that refresh to each other never end. **Ruled:** at-once refreshes are counted since the last arrival an
  action led to, whatever the address, at most five; a page still refreshing after them is unfinished, with its warning, and never cached. This replaces "followed once" of "S28 landed".
- **RS28-4, low.** `RequestHook.cs:174`: a `Refresh: 0` header counts like the meta tag. **RS28-5, low.** `PageWay.cs:228`: a refresh to a fragment of the page is no refresh, and only a GET is ended.
- **RS28-6, RS28-7, low.** 70 §6: main-frame navigation and redirect over all refused hosts, and the direct targets of `BrowserIsolationTests.cs:38` all asserted; successful scrape, batch and
  map on `/v2` with a secret in address and header leave nothing in logs and spans.
- **RS28-8.** Of the five mended proofs only the webhook rows were seen red without their rule. F33 sees the other four red, and says so.

## Code review of S28G (2026-12-23)

Read, not run. No high or medium finding. All accepted, for **F34** (feature, UI), beside F33, before the gate.

- **RS28G-1** (UX28G-5). `browser.js:12`: the heading's focus races the `?action=issue` dialog and is lost on the inert page. It is given when that dialog closes, if nothing else holds it.
- **RS28G-2.** `SettingRow.razor.cs:322`: after a save on a slow line the focus jumps back from another field. It moves only from the body or from within the row.
- **RS28G-3.** `SettingsPage.razor.cs:107`: a search still under way when `/settings` is asked for leaves the page without a section.
- **RS28G-4.** A convention: a component with a `DeferredFocus` calls both `RenderBegins` and `RenderShown`. **RS28G-5.** `KeyDialogBase.cs:163`: a refusal after the page was left gets its test.

## Less process for the rest (D137, 2026-12-23)

Maxi, 15:08 UTC: the process is excessive for what is left, orchestrate better and more efficiently. From here on, over `RESUME.md` and the slices' rows:

- **Side by side:** S29 (slot 3) and S30 (slot 4) start now beside F33 and F34, as they need little of the machine. S29 leaves F33's and F34's paths alone until those have landed; S30
  writes what stands and leaves marked gaps for the last figures.
- **Whole suites only at the gate.** A builder runs the tests its change touches and says so. The gate stays at three in a row (00 §13, item 3; two since D138); the last of them is the one with the
  network cut (70 §10), so that run isn't extra. S29's product fixes land before the gate.
- **One reviewer** reads F33 and F34 together. The UX look at F34 covers only the three flows it changed.
- **No more fix rounds for low findings.** High and medium ones are fixed. Low ones go as known limits into `docs/plan/99-roadmap.md` with their reason.

## S29 landed (2026-12-23)

- **S29-1, medium, left as it is: an exception to D137, owner call 62.** A tab ended for memory fails its page at once. The failure is told, the guide says so, the client can ask again; a
  second try would load the page that ate the memory once more, and mustn't repeat actions. Roadmap, "Known limits".
- S29-2, S29-3, S29-4, low: known limits. `tools/qa/offline-suite.sh` is the gate's third run. One early run of it had 89 "Process exited" beside another builder's Chrome, cause not
  found: the gate runs alone, and a repeat of it there is a finding, not a flake.

## F33 landed (2026-12-23)

- RS28-1 to RS28-8 are closed; the four proofs of RS28-8 were seen red without their rule. Beyond the ruling and accepted: over plain HTTP a page that refreshes at once counted as finished and
  was cached; it is unfinished now and goes to the browser.
- Left, low: a `Refresh` header of 1 s or more isn't waited for; a page whose template always reloads it costs seven visits a scrape and is never cached.
- F33 is reviewed at once, without waiting for F34 (against D137's one reviewer): that saves the wait.
- **Reviewed:** no high or medium finding. Low, a known limit: a click whose script navigates after a `fetch` doesn't restart the count.

## Two suites at the gate, not three (D138, 2026-12-23)

Decided by Maxi: the gate of S28 is two whole suites on one commit, green, a plain one and one with the network cut. A third equal run finds little more, and the known flakes were cured at
their cause. A red test: find the cause, fix it, run both again. It replaces "three in a row" wherever this file or the plan says so.

## F34 landed (2026-12-23)

- RS28G-1 to RS28G-5 are closed; the code review found nothing high or medium, the UX look passed. Two low points are known limits: a save takes the focus back from a button of its own
  row (as RS28G-2 was ruled), and the "Issue key" dialog opened by Ctrl+K needs Escape twice on a line of 400 ms (older than F34).

## The gate of S28 (2026-12-23)

- Passed, by D138: two whole suites on 8d198d68, the head of F34 before its last rebase. Plain (16:30 UTC): 7605 tests, 0 failed, 21 skipped, 1006 s. With the network cut (16:47 UTC):
  7605, 0 failed, 21 skipped, 1012 s; S29's "Process exited" didn't come back. Build and format clean. What landed after that commit is texts and pictures, no code.
- With it S28 is closed, and 00 §13 holds: the evidence stands in `docs/plan/HANDOVER.md`. `STATE` is `done`.

## Rebrand (2026-12-23)

- **D139. The product is Crawlstone,** until now it was called Flint and belonged to weboost. The repository moved to `crawlstone/crawlstone`. The new name holds everywhere, in
  these records too; only the pictures in `docs/qa/` and the messages of old commits still show the old one.
- **D140. No name kept an alias,** since nothing was deployed: settings are `Crawlstone__*` and `CRAWLSTONE_*`, API keys begin with `crawlstone_`, webhooks carry
  `X-Crawlstone-*`, robots.txt is read as `CrawlstoneBot`, the database, its user and the containers are `crawlstone`. A development database of before starts empty.
- **D141. The dashboard takes the brand's colors** (`docs/ui-rules.md` §2): stone greys, and amber on the main button alone.

## The Engine (2026-12-24)

- **D142. The backend becomes a library, `Crawlstone.Engine`;** `Crawlstone` is its one host here, with the dashboard in process. No `Crawlstone.Server`, no HTTP between
  dashboard and Engine: Maxi's SaaS is another repository. Card in `cards.md`, plan in `docs/plan/90-engine.md`, slices E1 to E3.
- **D143. No test project depends on another.** Each owns its helpers, and the same lines twice are fine: the projects may grow apart.
- **Review of E1:** no finding at the bar. → E3: `FeatureRegistrationTests` is split with the tests, so that a feature of the Engine registered only by the dashboard fails. Known
  limits: a host that sets its default or fallback policy with a plain `Configure` or `AddAuthorization` before `AddCrawlstoneEngine()` gets the Engine's (a key gets in, its users don't);
  `PostConfigure` wins. A host published as a single file or with startup hooks off can't read documents.
- **Review of E2:** no finding at the bar. Known limits: a development database from before the move holds the old type names in queued messages and events (D140, nothing deployed); a page
  opened in `src/Crawlstone/Features/*/Pages` no longer loads the `CLAUDE.md` of its feature by itself, the root table names it. Tests that were red or flaky
  before the split are not its work and stay as they are (decided by Maxi, 2026-12-24).
- **Review of E3,** accepted for E3F: **RE3-1** `Given_No_Key_The_Fake_Admin_Of_Development_Does_Not_Help` goes back to the product's tests, where there is a fake admin. **RE3-2** the model of
  `RunWithModelTests` checks again that it gets the page's text. **RE3-3** the product asks again whether each of its routes names a policy (`EndpointPolicyTests`), dashboard included.
  Known limits: the sweep for secrets in logs runs over the Engine's host only; a key on an unknown API route is asked of the Engine only.
