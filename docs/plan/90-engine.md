# The Engine as a project of its own

The card in `ledger/cards.md` says how much, this file says how. E1 untangles inside
`src/Crawlstone`, E2 moves the code, E3 splits the tests.

## 1. What goes where

| Engine | Host (`src/Crawlstone`) |
|---|---|
| every feature without its `Pages/`, `FeatureRegistration` | `Features/*/Pages`, all of `Features/Playground`, `Components/`, `wwwroot/` |
| `Infrastructure/` except the right column | `Infrastructure/Rendering`, `Hosting/DashboardDrain` |
| the API key scheme, `ApiRoutes`, `CallerExtensions`, `Policies.Api` | Authentik, cookies, the fake admin, sign-out, `AnonymousRoutes`, `Policies.Dashboard` |
| | `Program.cs`, `appsettings*.json` |

Namespaces follow the folders: `Crawlstone.Engine.Features.*`, `Crawlstone.Engine.Infrastructure.*`. Nothing is deployed
(D140), so stored type names need no care. Names of telemetry sources, data protectors and settings stay.

## 2. E1: untangle

1. **Job views.** What `IJobList` and `IJobDetail` need (the readers, their records, `DeliveryWords`, `PageText`, the
   registration with its Marten index) goes from `Features/Jobs/Pages` to `Features/Jobs/Views`. Words, scripts and
   components stay in `Pages`.
2. **Settings.** `ISettingsEditor` and `SettingsEditor` go to `Features/Settings`.
3. **No design system in the backend.** `ShownRows.Of` and `ShownJobs.Of` take the rows and whether older ones follow,
   not a `DataTablePage`. The label of `SearchProviderKind` moves from `EnumLabels` to `Features/Searching`.
4. **Documents.** `DocumentRuntime` names `Crawlstone.dll`; it takes the entry assembly, so any host can read a PDF.
5. **Sign-in.** The Engine alone registers the API key scheme and `Policies.Api`, which is its default and fallback
   policy. The host adds its schemes, `Policies.Dashboard` and today's "key or member" as default and fallback.
   `AuthenticationSchemes` keeps `ApiKey`; the others become `SignInSchemes`.
6. **HTTP.** The host hands its page errors to the pipeline, at the place where they stand now; without them the Engine
   answers every path as an API. The order of the middleware stays exactly as it is. Antiforgery belongs to the host.
7. **Entry points.** `AddCrawlstoneEngine()` and `MapCrawlstoneEngine(...)`, `AddDashboard()` and `MapDashboard()`;
   `Program.cs` calls these four. A lifecycle service that stands ahead of the features today still does.

## 3. E2: move

1. `src/Crawlstone.Engine` with `git mv`, so that the history follows; namespaces and usings by script.
2. What the host needs becomes public, and only that. No `InternalsVisibleTo` for `Crawlstone`.
3. Packages go to the project that uses them. Wolverine's `ServiceName` stays `Crawlstone`: its meter is named after it.
4. The tests stay in `Crawlstone.Tests` until E3 and see the internals until then. Tests of conventions read both
   projects; none loses a rule or a path. `Dockerfile` copies and restores both.
5. `CLAUDE.md` files move beside their code; the root one, `docs/bootstrap.md`, `docs/operations.md`, the agent
   definitions and `tools/qa` name the new paths. `docs/request.md` and old ledger records stay as they are.

## 4. E3: split the tests

No test project references another one, links its sources or sees its internals. Each owns its helpers and changes them at
its own pace: the same lines in two projects are fine, and nothing keeps them equal (decided by Maxi, 2026-12-24).

| Project | Holds | References |
|---|---|---|
| `Crawlstone.Engine.Tests` (new) | the tests of the Engine, the contract tests, the corpus, the test site, its host fixtures | Engine |
| `Crawlstone.Ui.Tests` | the design system, as today | Ui |
| `Crawlstone.Tests` | pages, components, playground, sign-in, the product as a whole: `CrawlstoneProcess`, start failures, the conventions over all sources | Crawlstone, and through it Engine and Ui |

1. **Helpers.** Each project has its own test basics (`UnitTestBase`, `Timeouts`, `TestFaker`, `TestValue`, `ITestData`,
   `TestDataCollection`, `Repository`) under its own namespace. `Crawlstone.Tests` gets its own component helpers and its
   own host fixture. A copy holds only what its project uses.
2. The fixtures of `Crawlstone.Engine.Tests` start a host with the Engine alone, never `Program`. Those of
   `Crawlstone.Tests` start the real `Program`.
3. A test class that checks both sides is split by what each test asks: of a key or an API path in the Engine's, of a
   session or a page in the product's. The assertions stay as they are.
4. The Engine shows its internals to `Crawlstone.Engine.Tests` alone. Where a page's test needs one, it takes the public
   way or the test belongs to the Engine; what fits neither goes into the report.
5. **The oldest SDK.** `Crawlstone.Tests.SdkFloor` becomes `Crawlstone.Engine.Tests.SdkFloor`: no suite of its own, but the
   contract tests built a second time against the first release. It is the one exception for linked sources: it compiles
   them and their helpers, and references the Engine alone.
6. The names of all tests are listed before and after, without their namespaces; nothing may be missing.
