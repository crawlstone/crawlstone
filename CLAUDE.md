# Working on Flint

Flint is weboost's self-hosted replacement for Firecrawl: one ASP.NET Core host on Marten, Wolverine and Blazor
(interactive server). This file is the map. Find your task, read what it points at, follow the rules. If you had to
dig for something, add it here.

## Start here

| Task | Read first |
|---|---|
| Know what to build | `docs/request.md`, the brief; it wins over assumptions |
| Know what exists and how to run it | `docs/bootstrap.md` |
| Find the next slice | `docs/plan/` and `ledger/` |
| Write production C# | skill `csharp-code-structure` |
| Write or change tests | skills `event-sourced-dotnet-integration-tests`, `csharp-test-formatting`, `test-data-catalog` |
| Test a page or component | skill `blazor-bunit-page-tests` |
| Build anything a person sees | `docs/ui-rules.md`, then `src/Flint/Components/Ui/` |
| Commit | skill `git-commit` |

The skills come from the `maxi10022` marketplace in `.claude/settings.json`. Where a session didn't install them, read
them from a checkout of Maxi10022/agent-skills (`plugins/<plugin>/skills/<name>/SKILL.md`). They are mandatory where
they apply. This file wins on conflict; name the conflict in your report.

## Rules

- **Verify, then say so.** A report names the commands you ran and their results. Unrun code is never called working.
- **Nobody reviews their own work.** A fresh agent reviews code, and another one the UI (`docs/ui-rules.md` §8).
- **Firecrawl is AGPL.** Learn its behavior from its public docs and API reference. Never copy or read its code.
- **No secrets** in code, tests, logs or commits. `.env` stays local; `.env.example` lists every variable.
- **Agents never deploy**, and there are no GitHub Actions workflows.

## Build and test

```bash
dotnet build -v q -clp:ErrorsOnly
dotnet test --solution Flint.slnx
dotnet format Flint.slnx --verify-no-changes
```

- Warnings are errors. All three pass before a commit.
- One class: `src/Flint.Tests/bin/Debug/net11.0/Flint.Tests -class 'Flint.Tests.Features.Status.*'` after a build
  (xUnit's own filters, `-method` for a method).
- Host tests need the Docker daemon. `scripts/dev-services.sh` starts it, with Postgres and SearXNG for the app. A
  session started in this folder runs it in the background (log: `.context/dev-services.log`); in any other session
  run it yourself.

## Where things go

```
src/Flint/Program.cs          calls AddFeatures() (Features/FeatureRegistration.cs), at most 15 lines
src/Flint/Features/<Feature>/ a vertical slice: endpoints, messages, events, documents, its pages, its Add<Feature>()
src/Flint/Infrastructure/     what all features share, a folder per concern
src/Flint/Components/Ui/      the design system, no app logic
src/Flint/Components/Shell/   the dashboard's frame: layout, navigation, theme
src/Flint/wwwroot/css/        tokens.css holds the only raw colors and sizes
src/Flint.Tests/              mirrors src/Flint; Testing/ and Support/ folders hold what tests share
deploy/, scripts/             container settings, scripts
```

The component gallery is `/dev/ui` (Development only); `tools/qa/shots.js` and `tools/qa/keys.js` shoot and keyboard-check
it and the shell against a running app (`tools/qa/serve.sh <port> <database>`; each file's head says how).

**A new feature** adds `Features/<Feature>/<Feature>Registration.cs` with `Add<Feature>()` in an `extension` block and
one line in `Features/FeatureRegistration.cs`. It registers its own Marten types, projections and Wolverine rules there
(`services.ConfigureMarten(...)`, `services.ConfigureWolverine(...)`). `Features/Status` is the smallest example.

**A new page** takes its `@page` route out of `Components/Shell/PlaceholderPage.razor`. Its sidebar entry stands in
`Components/Shell/Navigation/NavEntries.cs` already.

## House idioms

- **Vertical slices.** Features talk through events, Wolverine messages and contracts, never through each other's
  internals.
- **Endpoints** are Wolverine.HTTP methods in `<Name>Endpoint` classes, one per file. Everything is closed by default:
  an endpoint on an API path names `[Authorize(Policies.Api)]` or `[AllowAnonymous]`, one on any other route without a
  policy needs a signed-in member of the Authentik group. Open one with `[AllowAnonymous]` and say why. Errors are
  problem+json.
- **Event-source where history matters:** jobs, API keys, settings. Plain documents elsewhere. Work that must survive
  a restart is a Wolverine message; its queues are durable and the outbox is on.
- **Time and ids.** Inject `TimeProvider`, never read the clock. New ids come from `Ids`. `BannedSymbols.txt` fails
  the build otherwise.
- **C#.** File-scoped namespaces that equal the folder, one top-level type per file, records for values, guards first,
  `extension` blocks instead of `this` parameters, `is null`, 120 columns. A comment is one line that says why.
- **Telemetry.** A feature's `ActivitySource` and `Meter` are named `Flint.<Feature>`; the exporter picks them up.
  Never log a secret, a key or a connection string.
- **Settings.** Bootstrap settings live in `appsettings.json` as an options class with a `Section` constant, validated
  on start. A new one also gets its line in `.env.example`.
- **UI.** Semantic tokens only, scoped CSS, own components, no third-party library. Icons are Lucide: add the name to
  `Components/Ui/Foundations/icons.txt` and run `scripts/generate_icons.py` (`--help` says how). Look in Maxi10022/outreach before you
  write a base component: `docs/bootstrap.md` lists those not ported yet.
- **Tests.** Names read `Given_<state>_<outcome>`. Data comes from the catalog (`Data`), waits from `Timeouts`, the
  token from `Ct`. Every endpoint has an Alba test and every page state a bUnit test. Never skip or weaken a test.

`Conventions/` and `Testing/Conventions/` in the test project check most of this. A failure says what to do.

## Commits

- `<Past-tense verb> <file or feature>, <what changed>`, at most 72 characters, no prefix; a body only for the reason.
- One logical change per commit that builds and passes. Stage by pathspec, never `git add -A`. Never `--no-verify`.
- Everything lands on `main` and is pushed after each landed slice: `git pull --rebase origin main`, then push. No
  pull requests, no feature branches on origin, never a force-push.

## Traps

- `UseRouting()` stays after the error handling in `HttpRegistration`. Before it, a re-executed error page keeps the
  failed request's endpoint and answers 404.
- Outside Development the cookies are `Secure`, so a plain-http request that needs an antiforgery token fails. Behind
  Traefik, `Flint:ForwardedHeaders` must name its network. `ProductionFixture` sends https.
- A proxy at a private address, this machine included, is unused until `Flint:Proxies:AllowedPrivateHosts` names it.
- `FixtureBase` empties `Flint:Proxies:TestUrl`. With a test page, a made-up proxy fails its first test and rests.
- A component that serves several routes without parameters isn't rendered again when a navigation stays on it:
  subscribe to `LocationChanged`, as `PlaceholderPage` does.
- Under `/v2` only `CompatErrors` writes an error, and its problem writer stays registered before `AddProblemDetails`:
  the framework asks the writers in order, and its own takes every request that accepts JSON.
- `src/Flint.Tests/Contract` also compiles into `Flint.Tests.SdkFloor` against SDK 1.0.0. An extension block there is
  `internal`, or the floor sees it twice.
- bUnit refuses registrations after the first resolved service: register in `InitializeComponentServices` and resolve
  after it.
- In Claude Code's cloud VM a container reaches the internet only through the VM's proxy. `scripts/dev-services.sh`
  arranges that for SearXNG; a plain `docker compose up searxng` starts there but finds nothing.
- A runtime setting is a `[Setting]` property of a `[RuntimeSettings]` class in its feature, found without a
  registration, validated by its attributes and `IValidateOptions<T>`. Read it through `IOptionsMonitor<T>`: the
  dashboard's value never reaches `IConfiguration`, and `IOptions<T>` keeps the one from the start.
- An event the audit log tells belongs to its feature's `IAuditSource` (`AddAuditSource<T>()`). It is built while Marten
  starts, so a source that takes `IDocumentStore` never resolves.
- Marten writes the stream's version into an aggregate's member named `Version`, and an inline projection reads it as
  0 for events of an existing stream (quick append). Count changes yourself, under another name (`SettingOverrides`).
- `QueueSqlCommand` with a `select` in a session that also saves events or versioned documents shifts the results
  Marten reads (`InvalidCastException`). Queue a command that returns no rows.
- The path decides who may call: on `/api`, `/v2`, `/files` and `/openapi` a key alone counts, a session is not even
  read; everywhere else a key counts for nothing. In Development the fake admin passes an API route without a policy,
  production answers it 401, so name `[Authorize(Policies.Api)]` on every API endpoint. `EndpointPolicyTests` checks it.
- An endpoint a client polls for a job carries `[StatusRequest]`, or it uses up the key's own limit.
- Nothing sends a request to a user's URL with an `HttpClient` of its own: pages go through `IPageFetcher`, which checks
  every address it dials. In a test the host resolves only the names of its test site: take `Site.NewHost()`.
- The fetcher's timeouts and gaps run on `NetworkClock`, which is real time in host tests too. Only what is stored, such
  as when a robots.txt expires, follows the fixture's `Clock`.
- AngleSharp matches a selector with combinators in exponential time on a deep DOM. A caller's selector goes through
  `SelectorMatcher`, never `QuerySelectorAll`.
- ReverseMarkdown takes no token: `MarkdownWriter` stops it through its element filter. It reads a wrapper's class: a
  fence's language is on `code`.
- What `Boilerplate` or `HiddenElements` takes for a frame is gone without a word, and that is worse than a menu too many.
  A class or an id names chapters as well (`#related-objects`, `a.header`): try a new word on many real pages first.
- `LiteralText` sends signs past ReverseMarkdown as noncharacters (U+FDD0 to U+FDD7). Text put into the DOM after it is
  escaped as usual; a formula stands in `span.flint-formula`.
- A test of cost measures its own thread's work (`ThreadWork`) or memory, for a page and one four times as large, never
  the clock: a busy machine fails the clock.
- AngleSharp goes through every script, frame, embed and base of a document whenever a node leaves it, copies open
  formatting elements into each block, and ReverseMarkdown pads each row to the widest. Clean the `ReadingCopy`, count
  what you add in `PageBudget`, and look things up once with `Descendants`.
- A changed `/api/v1` contract fails `OpenApiTests`: run it with `ACCEPT_SNAPSHOTS=1`, read the diff of
  `src/Flint.Tests/Infrastructure/Http/Support/openapi.v1.json` and commit it with the change.
- The tests have the namespace `Flint.Tests.Features.Activity`: name the span type `System.Diagnostics.Activity` there.
- Chrome's only way out is `EgressGateway`, which checks every address. A new launch flag, context option or CDP call
  must not open another: `BrowserIsolationTests` tries WebRTC, QUIC, preconnect and the like. In Chrome 158 the WebRTC
  switch is `--webrtc-ip-handling-policy`; the one with `force-` in front does nothing.
- A caller's headers reach a browser page through `RequestHook` only. Playwright's `ExtraHTTPHeaders` and route
  overrides follow a redirect to another site.
- Playwright's load states never come for a page whose script leaves for a file or a 204 while it loads. Wait with
  `PageScripts`, and bound every wait by the fetch's token.
- Browser tests need a Chrome: `CHROME_PATH`, or the VM's `/opt/pw-browsers/chromium`. A page there that fetches a
  refused address with `no-cors` sees an opaque answer, the gateway's own 403, not an error.
- `DataTableColumn.Width` is a percentage, not pixels: two large widths squeeze the other columns to nothing.
- The shell cascades the browser's `TimeZoneInfo` to the page. Show a moment with `RelativeTime`, which reads it; the
  server's own zone is UTC.
- A page's words for an enum come from `Components/Words/EnumLabels.cs`; a new value needs its label there.
- `value="@..."` beside `@oninput` loses typed letters when the server is away: an older render overwrites newer
  typing. Bind with `@bind:get`, `@bind:set` and `@bind:event="oninput"`; `tools/qa/typing.js` shows it.
- A filter the query string holds is a `FilterInput`: a page that writes its own navigation back into a field
  overwrites newer typing.
- Pages are not prerendered, so a host test sees no page content: test a page's content with bUnit.
- PdfPig runs only in `DocumentWorker`, a process `DocumentProcess` starts through `StartupHook`: a PDF of 800 bytes
  overflows its stack, and `PdfDocument.Open` takes no token. Nothing in that process may expect the host, its settings
  or its secrets. Only the parser tests, on documents they made, call `PdfParser` in their own process.
- PdfPig swallows what a font or a table of its own fails with, memory included, and takes the page for a scanned one.
  A limit in a parser throws `FlintException` with `TooLarge`: `DocumentWorker` notes it, and every
  `OutOfMemoryException`, where it is thrown. A filter of a new PdfPig needs its size in `PdfUnpackedSize`.
- .NET ends with code 134 for a stack overflow in PdfPig and for a missing ICU alike. `DocumentExit` reads the first
  words of stderr, and only what a document can do is "damaged".
- The Open XML SDK reads the main part under any name, in pieces, and with any content type. `WordParser` checks every
  part, never by its name.
- PostgreSQL refuses U+0000 in jsonb. The text of a page and its metadata lose it in `ContentReader` and `MetadataText`;
  what comes into a result another way must lose it too.
- `scripts/dev-services.sh` run in a worktree recreates the shared SearXNG with that worktree's settings. To try other
  settings, start a container of your own on a port of your slot.
- SearXNG answers 200 without a hit when its engines are refused (`unresponsive_engines`): that is a failure, and an
  engine name it doesn't know is silently replaced by the defaults.
- Over plain http a site's answer through an `http` proxy looks like the proxy's own, and whoever has pages fetched may
  own the site. `CarriedAnswers` asks the proxy for a tunnel to tell them apart; blame a proxy for nothing a site can
  bring about, report it as `ProxyFault.Suspect` and let its test decide.
- The failed test of a suspicion counts like one failed page, every other failed test rests the proxy at once
  (`ProxyHealthChange.IsCertain`). Whoever takes a proxy from `ProxyCheckQueue` releases it, or it is never tested again.
- A proxy that breaks connections off counts as failed only if nothing came through it for two minutes and no test can
  tell (`ProxyTestability`): some do so for every site that is down. That a test page was away is forgotten after ten
  minutes.
- `SocketsHttpHandler` sends a GET again over a new connection when the first one closes without an answer.
- `SocketsHttpHandler` answers every 407 to a plain-http page with the password of an `http` proxy, also one the site
  sent. So no handler has it: `HttpExchange` adds it once the proxy asked itself, and uses each connection once, since
  some proxies read a connection's first request only. Open: one that asks and passes every header on.
- Such a 407 is the site's only once a tunnel to it opened with the same login (`ProxyLogins`). A proxy that hangs,
  hangs up or answers 429 or 5xx when Flint asks it said nothing: never read that as a no.
- What an `http` proxy carried as robots.txt is stored for everybody only when it is a 2xx, 404 or 410 (`RobotsPolicy`):
  any other refusal may be the proxy's own, so it holds for that proxy alone, for a minute.
- Whatever writes or deletes a proxy's health takes its lock (`ProxyHealthStorage`) after the lock of the proxies, never
  before it, and a write under way is not cancelled: cut off as it commits, it would be counted twice.
- A Blazor pointer, wheel or scroll handler sends every move over the circuit. Report changes from a script, as
  `PointerHighlight` does for lists; `PointerConventionTests` refuses the handlers and `tools/qa/hover.js` counts.
- Every change of a job's pages, counts or end goes through a `JobChange`, under the job's lock. A page it added or moved
  is not in the database before it is saved, so a query in between doesn't see it: `FindPendingAsync` adds them itself.
- A message sent through the outbox is handled right after the commit, while the handler that sent it still runs. What
  drops a "second" message for the same thing loses the next one: `RunningPages` lets it wait instead.
- Wolverine binds a query to a `[FromQuery]` record only through its constructor: `init` properties don't compile.
- `Infrastructure/Urls/Suffixes/public_suffix_list.dat` is the file of publicsuffix.org, never edited: a newer one
  replaces it. `PublicSuffixes.resx` embeds it.
- A crawl and a map write addresses through `PageAddress` only, and compare them through `CrawlAddress` or `MapAddress`.
  `PageKey.Of` alone keeps session ids and the query, and the same page would come twice.
- A page of a job waits (a delay, a slow host, a free worker) before `PageRunner` starts its scrape. A wait inside the
  scrape uses up the page's timeout and a worker of all jobs.
- No suite test runs `wwwroot/js/pointer.js`: a change of it runs `tools/qa/hover.js` against the running app.
- Whatever a job asks a site for goes through `Visits`: the turn at a slow host first, one of the places for those
  (`SlowShare`, half of the workers), then a worker (`PageSlots`).
  Whoever waits for a turn with a worker in hand keeps every job waiting, and two turns in one hand wait for each other.
- What a job waits for long, it waits for in the queue `job-pages-waiting`; `job-pages` has places for all jobs alone.
  Pages with `delayMs` share its 2,048 places with those of slow hosts: past that, they hold each other up.
- A page with `Starts` was under way when Flint ended, and runs without others beside it, or they fail with the one that
  ends Flint each time.
- A page's actions run once: `PageActions` marks the page before its scrape, and only a scrape that surely began none
  takes the mark away. Whatever tries a page again asks `MayHaveActed` or `PageOutcome.IsLast` first.
- The scraper keeps a page's files for `Retention:FileHours`. A job's live as long as its results: `PageFinisher` keeps
  them, the sweep deletes them by `JobPage.Files`.
- A webhook's events are rows (`WebhookDelivery`), told in `JobChange` and saved with it, never messages. One instance
  at a time delivers a job's lane (`WebhookLanes`), outside any transaction. A failure that is not the receiver's silence
  must not make the lane rest, or one bad event holds up the others.
- Whatever writes or deletes a job's lane or its deliveries takes `WebhookLane.LockOf`, after the job's lock: `Store`
  brings back what a delete in between took away. A cancel only marks the lane; whoever takes it next gives up the rest.
- In a test, patch a `Job` once it has ended: its end writes the document anew from what it loaded before.
- A webhook's address can be a password: it stands in the encrypted request alone, never in a row, a log, a span or an
  error. `JobSecrecyTests` looks.
- A second host of a test needs the resolver, the allowed hosts and the empty proxy of `FixtureBase` too, or it asks the
  VM's proxy for the test site and gets a 502, which counts as a page.
- An `XmlReader` keeps every name, the depth and all attributes of an element, and a few packed kilobytes hold millions.
  `SitemapParser` reads through `NodeLimitStream` and `FewNames`; a new form of file needs the same limits.
- A request's actions run once, since a form may have been sent. `ActionProgress` alone decides: whatever could start a
  fetch over asks its `HasBegun`, and a failure after that leaves through `EndWith`, whose status no client repeats.
- Chrome sends a request again by itself, a form too, when a connection it used before breaks off without an answer. So
  the gateway answers a broken form over http, and `RequestHook` ends the host's tunnels before a form goes out over
  https, in a scrape with actions alone: a page's other streams end with them.
- A caller's script runs through `CallerScript`, never `PageScripts`, which runs a script again after a navigation. What
  Flint runs in that world later must be made in `Prepare`, before a script could change the language there.
- What actions type is for the site the caller named (`NamedSite`). Whatever reaches the page calls `ActionBounds.Check`
  right before, behind every wait: the page may have left by itself meanwhile, and the next one has fields too. Only an
  action that can lead elsewhere lifts it.
- A context's number names no page: another site counts from 1 again. A call that must reach the page it was meant for
  passes an object made there, which Chrome refuses anywhere else.
- A table that others add to while it is read takes its rows from `LiveRows`: `Show(load, countNew)` per filter,
  `Provider` for the `DataTable`, `NewCount` and `ShowNew` for a `NewRowsButton`. Reload it with `ShowNew`, never on an
  update. Any other live page takes `LiveRefresh` and hands the token it gets to every query. `tools/qa/live.js` checks.
- Rows that change while read get `LiveRows`' `RowRefresh` (read by id) and `DataTable.Live`, both or neither: the rows
  on screen are swapped where they stand, and a dropped page comes back by its ids. `tools/qa/jobs-live.js` checks.
- A hand-written index definition stands in the words Postgres writes back, or Marten builds the index anew on every
  start: `substr(...)`, not `left(...)`. `RequestIndexesTests` checks. An index on a text without a limit loses the rows
  whose text is longer than about 2,700 bytes.
- The library of the model client rewrites a JSON Schema on its way out (every property required, limits as words) and
  fails on some. `VerbatimSchemaClient` sends it as written: a new client of `IChatClientFactory` goes through it.
- A provider's exception can quote the key or the prompt. `ModelCalls` alone sees it, and turns it into words of Flint's
  own without the exception inside: never log one or hand it on.
- NJsonSchema ignores `const`, breaks on a `$ref` inside a definition and can't be stopped. A caller's schema goes
  through `JsonQueryRules` first, then `SchemaValidator`, whose budget of steps ends every check.
- A test of the formats `json` and `summary` scripts the model per page: `ModelFixture.ModelFor(text)`. Without the `Llm`
  settings a host has none, and both answer `llm_unavailable`.
- Every address a map keeps takes its length from `AddressShare`, and all maps together share one `AddressRoom`: a site
  with addresses of 2,000 characters fills the memory otherwise. Whatever finds more pages for a map asks it first.
- A second Escape closes a dialog the page holds open, and raises `OnClosed`. A dialog that must stay, such as one
  showing a secret, checks its `Open` there before it takes itself away, as `KeyDialogBase` does.
- Over a slow line a click on a button that is gone still reaches its handler, and a second submit runs after the first.
  A change that can't be shown again checks its state in the handler, not through `Disabled` alone, as `KeyDialogBase`
  does; `tools/qa/new-key.js` tries every order.
- A page's first render comes before `OnParametersSet` while `OnInitializedAsync` waits. A query that asks for an
  action is dropped from the address only once `OnParametersSet` has seen it, as `ApiKeysPage` does.
- Whatever has an end of its own (`ExpiresAt`) is deleted by the sweep: index the moment and register
  `services.AddRetention<T>(...)` beside it, or `RetentionTests` fails. Never delete it with a `DeleteWhere` of your own.
- The host stops its services one after the other, so what works for a request or a message ends in `GracefulShutdown`,
  before any of them. Work of another kind takes `ShutdownSignal`: `Stopping` begins nothing new, `GraceOver` gives up.
- No span, metric or log names a site. `SpanRedaction` and `MetricTags` see to it for every library: a new meter that
  tags hosts needs its row in `MetricTags`, and a log message takes an id, never a URL or a host.
- Text of a fetched page is shown as text, or through the playground's `SafeMarkdown`, never as a `MarkupString`: Markdig
  copies a reference's address for each use while it parses, so a small text fills gigabytes without its guards.
- The playground's `FetchWatch` reads the rung from the span names `fetch.<rung>` of `Flint.Fetching`: renaming them
  takes the status away.
- A field's `maxlength` bounds what one key sends over the circuit: SignalR closes it at 32 KB (`FieldLimits`).
- `Tabs` within `Tabs` need the same `Variant`, or the outer one's look shows on the inner one.
- A webhook of a job started through `/v2` hears `completed` of every end, a failed or cancelled one too: Firecrawl has no other event. A native
  job's webhook hears `failed`, and nothing of a cancel (`JobProgress.TellsOfCancel`).
- An id in a `/v2` route is `{id:guid}`, or `UnknownRoutes` takes every word in its place for that route and answers 405 instead of 404.
- The SDK follows `next` until there is none, and to its own scheme, host and port alone. Build links under `/v2` with `PublicAddress`.
- A message from the browser may hold 32 KB, a longer one ends the circuit: take a large text as a stream
  (`ProxyImporter.razor.js`). For `InvokeAsync<IJSStreamReference>` the script returns the bytes themselves.
- `DataTable` rows are keyed: a row, its menu and its focus belong to the item, or to what `ItemKey` names (give one
  when items change in place). Virtualize scrolls its box on Home and End from any control inside, prevented or not;
  `keyboard.js` hides those two from the box for a widget that handles them.
- A sitemap that can't be read, or not to its end, is a gap of the `SitemapReading` (`HasGaps`), which a map tells as a
  warning. A 404 or 410 is none, nor is a page in place of a file the site never named: many answer everything with one.
- A script that waits for a timer or a socket asks the network nothing, so quiet alone doesn't end the wait for a page of
  under 200 characters: `PageReadiness` says whether it is written. A test page of one sentence with a script takes all of
  `MaxSettleMs`; give it a heading, a link or a button.
- Chrome has its sandbox in the container only with `deploy/chrome/seccomp.json`; as root, as in the VM's tests, never.
  `ChromeStarter` alone decides, and tests of it take `ScriptedChrome`.
- A new Chrome changes the `Dockerfile`, `ChromeIdentity.MajorVersion` and `ChromeIdentity.Brands`, whose words Chrome
  shuffles with each version.
- bUnit writes `blazor:elementReference` only into the render that made the element. On a page that renders again by
  itself, as when its list arrives, take `ReferenceId` of the component, and search and click within one `InvokeAsync`.
- A click over a slow line was meant for what the browser showed then. An action that ends something for good goes with the
  version the browser has shown for certain (`BrowserEcho`, `SettingRow`), never with the newest: `State.Version` at the
  moment of the click undoes unseen what somebody else just did. `tools/qa/secret-conflict.js` checks.
- A setting's version counts over all settings, so nobody can work out the next one: a change tells its own (`SavedVersion`).
