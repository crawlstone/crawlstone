# Working on Crawlstone

Crawlstone is a self-hosted replacement for Firecrawl: one ASP.NET Core host on Marten, Wolverine and Blazor
(interactive server). This file is the map. Find your task, read what it points at, follow the rules. If you had to
dig for something, add it here.

## Start here

| Task | Read first |
|---|---|
| Know what to build | `docs/request.md`, the brief; it wins over assumptions |
| Know what exists and how to run it | `docs/bootstrap.md` |
| Touch a feature you don't know | the `CLAUDE.md` in its folder, see [Traps](#traps) |
| Run it on a server | `docs/operations.md` |
| Find the next slice | `docs/plan/` and `ledger/` |
| Write production C# | skill `csharp-code-structure` |
| Write or change tests | skills `event-sourced-dotnet-integration-tests`, `csharp-test-formatting`, `test-data-catalog` |
| Test a page or component | skill `blazor-bunit-page-tests` |
| Build anything a person sees | `docs/ui-rules.md`, then `src/Crawlstone.Ui/` and its `CLAUDE.md` |
| Commit | skill `git-commit` |

The skills come from the `maxi10022` marketplace in `.claude/settings.json`. Where a session didn't install them, read
them from a checkout of Maxi10022/agent-skills (`plugins/<plugin>/skills/<name>/SKILL.md`). They are mandatory where
they apply. This file wins on conflict; name the conflict in your report.

Other people's skills, from the other marketplaces there, help where ours are silent. They are optional, and lose to
this file, `docs/` and our own skills:

| Plugin | Use | Mind |
|---|---|---|
| `dotnet-blazor` | `author-component`, `use-js-interop` | what it gets wrong for us: end of `src/Crawlstone/Components/CLAUDE.md` |
| `sharp-edges` | code on a trust boundary: fetching, proxies, keys, sign-in, webhooks | read its C# and auth references only |
| `differential-review` | a security review of a range, when asked for one | its report goes to `.context/`, never into a commit |
| `dotnet-skills` | `opentelemetry-net-instrumentation`, `csharp-concurrency-patterns`, `ilspy-decompile` | not its C# style, Testcontainers, EF Core, Akka or Aspire skills; `dotnet-slopwatch` needs a tool we don't have |

## Rules

- **Verify, then say so.** A report names the commands you ran and their results. Unrun code is never called working.
- **Nobody reviews their own work.** A fresh agent reviews code, and another one the UI (`docs/ui-rules.md` §8).
- **Firecrawl is AGPL.** Learn its behavior from its public docs and API reference. Never copy or read its code.
- **No secrets** in code, tests, logs or commits. `.env` stays local; `.env.example` lists every variable.
- **Agents never deploy**, and there are no GitHub Actions workflows.

## Build and test

```bash
dotnet build -v q -clp:ErrorsOnly
dotnet test --solution Crawlstone.slnx
dotnet format Crawlstone.slnx --verify-no-changes
```

- Warnings are errors. All three pass before a commit.
- One class, after a build (xUnit's own filters, `-method` for a method):
  `src/<Project>/bin/Debug/net11.0/<Project> -class '<Project>.Features.Status.*'` with `Crawlstone.Engine.Tests`,
  `Crawlstone.Tests` or `Crawlstone.Ui.Tests` as `<Project>`.
- Host tests need the Docker daemon. `scripts/dev-services.sh` starts it, with Postgres and SearXNG for the app. A
  session started in this folder runs it in the background (log: `.context/dev-services.log`); in any other session
  run it yourself.

## Where things go

```
src/Crawlstone.Engine/             the whole backend, a library: EngineRegistration.cs adds and maps it
  Features/<Feature>/              a vertical slice: endpoints, messages, events, documents, its Add<Feature>()
  Infrastructure/                  what all features share, a folder per concern
src/Crawlstone/                    the one host: the Engine and the dashboard in one process
  Program.cs                       adds and maps the Engine, then the dashboard, at most 20 lines
  Features/<Feature>/Pages/        a feature's pages; Features/Playground is a feature of the host alone
  Infrastructure/                  what only the host needs: sign-in, rendering, the drain of circuits
  Components/Shell/                the dashboard's frame: layout, navigation, theme
src/Crawlstone.Ui/                 the design system, no app logic: <Group>/<Family>/, scripts, fonts, global styles
src/Crawlstone.Ui/wwwroot/css/     tokens.css holds the only raw colors and sizes
src/Crawlstone.Engine.Tests/      mirrors src/Crawlstone.Engine; its hosts are the Engine alone, a key opens them
src/Crawlstone.Tests/             mirrors src/Crawlstone; pages, sign-in, the product as a whole, conventions
src/Crawlstone.Ui.Tests/          mirrors src/Crawlstone.Ui
                                  no test project references another; each has its own Testing/ and Support/ folders
deploy/, scripts/                  container settings, scripts
```

The component gallery is `/dev/ui` (Development only); `tools/qa/shots.js` and `tools/qa/keys.js` shoot and
keyboard-check it and the shell against a running app (`tools/qa/serve.sh <port> <database>`; each file's head says
how).

**A new feature** adds `Features/<Feature>/<Feature>Registration.cs` in the Engine with `Add<Feature>()`, a
`this` method, and one line in its `Features/FeatureRegistration.cs`; one of the host alone, like the playground, is
added in `Program.cs`. It registers its own Marten types, projections and Wolverine rules there
(`services.ConfigureMarten(...)`, `services.ConfigureWolverine(...)`). `Features/Status` is the smallest example.

**A new page** is a `@page` component in its feature's `Pages/`, in the host. One the sidebar shows has its entry in
`Components/Shell/Navigation/NavEntries.cs`.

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
  `is null`, 120 columns. A comment is one line that says why.
- **Extensions.** `extension` blocks are for behavior on a type, such as a domain record. Setup and configuration
  (`IServiceCollection`, `WebApplication`, `StoreOptions` and the like) take plain `this` methods, never a block.
- **Telemetry.** A feature's `ActivitySource` and `Meter` are named `Crawlstone.<Feature>`; the exporter picks them up.
  Never log a secret, a key or a connection string.
- **Settings.** Bootstrap settings live in `appsettings.json` as an options class with a `Section` constant and an
  `<Options>Validator` (FluentValidation) beside it, checked on start: register the `IValidator<T>`, then
  `services.AddOptionsWithFluentValidation<T>(T.Section)`. Its messages name the whole key, since nothing else does. A
  new setting also gets its line in `.env.example`.
- **UI.** Semantic tokens only, scoped CSS, own components, no third-party library. Icons are Lucide: add the name to
  `src/Crawlstone.Ui/Foundations/Icons/icons.txt` and run `scripts/generate_icons.py` (`--help` says how). Look in
  Maxi10022/outreach before you write a base component: `docs/bootstrap.md` lists those not ported yet.
- **Tests.** Names read `Given_<state>_<outcome>`. Data comes from the catalog (`Data`), waits from `Timeouts`, the
  token from `Ct`. Every endpoint has an Alba test and every page state a bUnit test. Never skip or weaken a test.

A new test goes where its question belongs: of a key, an API path or a service of the Engine into
`Crawlstone.Engine.Tests`, of a component of the design system into `Crawlstone.Ui.Tests`, of a page, a session or the
whole product into `Crawlstone.Tests`. The projects stay independent: a helper two of them need stands in both, each
changes its own, and nothing keeps them equal. `ProjectBoundaryTests` holds that.

`Conventions/` and `Testing/Conventions/` in the test project check most of this. A failure says what to do.

## Commits

- `<Past-tense verb> <file or feature>, <what changed>`, at most 72 characters, no prefix; a body only for the reason.
- One logical change per commit that builds and passes. Stage by pathspec, never `git add -A`. Never `--no-verify`.
- Everything lands on `main` and is pushed after each landed slice: `git pull --rebase origin main`, then push. No
  pull requests, no feature branches on origin, never a force-push.

## Traps

More of them stand in a `CLAUDE.md` beside the code. Claude Code reads that one by itself once you open a file in its
folder. Working from elsewhere, as in the tests of a feature, read it yourself first:

| You change | Read |
|---|---|
| a page or a component, wherever it is | `src/Crawlstone/Components/CLAUDE.md`, for the design system `src/Crawlstone.Ui/CLAUDE.md` |
| the host, Marten documents and indexes, audit entries | `src/Crawlstone.Engine/Infrastructure/CLAUDE.md` |
| fetching, Chrome, actions | `src/Crawlstone.Engine/Features/Fetching/CLAUDE.md` |
| proxies, `Fetching/Http`, `Fetching/Robots` | `src/Crawlstone.Engine/Features/Proxies/CLAUDE.md` |
| HTML to markdown, PDF, Word | `src/Crawlstone.Engine/Features/Content/CLAUDE.md` |
| jobs, crawls, webhooks | `src/Crawlstone.Engine/Features/Jobs/CLAUDE.md`, for addresses and sitemaps `Mapping/CLAUDE.md` |
| `/v2` and its contract tests | `src/Crawlstone.Engine/Features/Compat/CLAUDE.md` |
| search, the language model, settings, the playground | `CLAUDE.md` in the Engine's `Features/Searching`, `Extraction`, `Settings`, the host's `Features/Playground` |
| tests | the `CLAUDE.md` of `src/Crawlstone.Engine.Tests` or `src/Crawlstone.Tests` |

**A new trap** goes into the file of its feature, here only when every session needs it. These hold everywhere:

- A runtime setting is a `[Setting]` property of a `[RuntimeSettings]` class in its feature, found without a
  registration, as is the `SettingsValidator<T>` with its rules, which every such class needs. Read it through `IOptionsMonitor<T>`: the
  dashboard's value never reaches `IConfiguration`, and `IOptions<T>` keeps the one from the start.
- `QueueSqlCommand` with a `select` in a session that also saves events or versioned documents shifts the results
  Marten reads (`InvalidCastException`). Queue a command that returns no rows.
- The path decides who may call: on `/api`, `/v2`, `/files` and `/openapi` a key alone counts, a session is not even
  read; everywhere else a key counts for nothing. In Development the fake admin passes an API route without a policy,
  production answers it 401, so name `[Authorize(Policies.Api)]` on every API endpoint. `EndpointPolicyTests` checks it.
- Nothing sends a request to a user's URL with an `HttpClient` of its own: pages go through `IPageFetcher`, which checks
  every address it dials. In a test the host resolves only the names of its test site: take `Site.NewHost()`.
- A changed `/api/v1` contract fails `OpenApiTests`: run it with `ACCEPT_SNAPSHOTS=1`, read the diff of
  `src/Crawlstone.Engine.Tests/Infrastructure/Http/Support/openapi.v1.json` and commit it with the change.
- Browser tests need a Chrome: `CHROME_PATH`, or the VM's `/opt/pw-browsers/chromium`. A page there that fetches a
  refused address with `no-cors` sees an opaque answer, the gateway's own 403, not an error.
- PostgreSQL refuses U+0000 in jsonb. The text of a page and its metadata lose it in `ContentReader` and `MetadataText`;
  what comes into a result another way must lose it too.
- `scripts/dev-services.sh` run in a worktree recreates the shared SearXNG with that worktree's settings. To try other
  settings, start a container of your own on a port of your slot.
- A message sent through the outbox is handled right after the commit, while the handler that sent it still runs. What
  drops a "second" message for the same thing loses the next one: `RunningPages` lets it wait instead.
- Wolverine binds a query to a `[FromQuery]` record only through its constructor: `init` properties don't compile.
- Whatever has an end of its own (`ExpiresAt`) is deleted by the sweep: index the moment and register
  `services.AddRetention<T>(...)` beside it, or `RetentionTests` fails. Never delete it with a `DeleteWhere` of your
  own.
- No span, metric or log names a site. `SpanRedaction` and `MetricTags` see to it for every library: a new meter that
  tags hosts needs its row in `MetricTags`, and a log message takes an id, never a URL or a host.
