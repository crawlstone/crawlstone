# Working on Crawlstone

Crawlstone is a self-hosted replacement for Firecrawl: one ASP.NET Core host on Marten, Wolverine and Blazor
(interactive server). This file is the entrypoint for agents. Find your task, read what its row names, and start.

| Task | Read | Skills |
|---|---|---|
| Any C# | the `CLAUDE.md` of the folder you change, see [Traps](#traps) | `csharp-code-structure` |
| A new slice, folder or project, or a move | [Where things go](#where-things-go) | `dotnet-app-structure` |
| Tests | the test project's `CLAUDE.md` | `event-sourced-dotnet-integration-tests`, `csharp-test-formatting`, `test-data-catalog` |
| A page or component | `docs/ui-rules.md`, `src/Crawlstone/Components/CLAUDE.md` | `blazor-bunit-page-tests` |
| The look or layout of a page | `docs/ui-rules.md`, which wins over the skill | `interface-design`, in `.claude/skills` |
| Understand the design | `docs/architecture.md` | |
| Run or debug it locally | `docs/development.md` | |
| Native API or `/v2` | `docs/api.md`, `docs/api/`, `docs/migrate-from-firecrawl.md` | |
| Deployment, settings | `docs/self-hosting.md`, `docs/install/`, `docs/operations.md`, `docs/configuration.md` | `dotnet-env-configuration` for a setting |
| Docs, a `CLAUDE.md`, a config comment | [Docs](#docs) | `concise-docs` |
| The build, a release, a workflow | `build/CLAUDE.md`, `docs/development.md` | `csharp-code-structure` |
| Look for open work or a known limit | `docs/backlog.md` | |
| Commit | [Commits](#commits) | `git-commit` |

The skills are mandatory where they apply. All but `interface-design` come from the `maxi10022` marketplace; where a
session doesn't have them, read them in a checkout of Maxi10022/agent-skills. This file wins over any skill. The other
marketplaces in `.claude/settings.json` are optional help.

## Rules

- **Verify, then say so.** Name the commands you ran and their results. Never call unrun code working.
- **Don't dig into failing tests you most likely didn't break.** Run a newly red test alone: green is a flake. Still
  red, look briefly whether your change broke it, and fix that. Otherwise only name the test in your report.
- **Nobody reviews their own work.** A fresh `crawlstone-reviewer` reviews code, `crawlstone-ux-reviewer` pages.
- **Never read or copy Firecrawl's code**, it is AGPL. Its public docs are fine.
- **No secrets** in code, tests, logs or commits.
- **Agents never deploy** and never push a version tag: it starts the release workflow.

## Build and test

```bash
dotnet build -v q -clp:ErrorsOnly                      # warnings are errors
./build.sh Test                                        # needs Docker, takes 10 to 17 minutes
dotnet format Crawlstone.slnx --verify-no-changes
```

All three pass before a commit. After a change in `docs/` run `npm run build` there too; it fails on a dead link.
While you work, run one class after a build, with `-method` for one test:
`src/<Project>/bin/Debug/net11.0/<Project> -class '<Project>.Status.*'`. The browser tests need `CHROME_PATH` for that:
`~/.cache/crawlstone/ungoogled-chromium-<version>/chrome`, which `./build.sh SetUpTestEnvironment` downloads.

## Where things go

```
src/Crawlstone.Engine/         the backend, a library
  <Slice>/                     a vertical slice: endpoints, messages, events, documents
  Infrastructure/<Folder>/     what serves the whole Engine and is no slice, as Security or Critterstack
src/Crawlstone/                the one host: the Engine plus the dashboard
  Components/<Slice>/          a slice's pages and components, flat
  Components/Layout/           the shell; Pages/ documents and not-found, Shared/ what pages share
  <Slice>/                     the rest of a slice's C#
  Common/<Folder>/             what serves the whole app
  Security/                    sign-in, policies, the routes that need no session
src/Crawlstone.Dashboard/      the playground, activity, request log and jobs, the palette and the theme, for every host of the Engine
  Components/<Slice>/          its boards: a page without its route, its data comes in as parameters
src/Crawlstone.Ui/             the design system, no app logic
src/<Project>.Tests/           mirrors its project; test projects never reference each other
build/                         the Fallout build: Components/ has the targets, Workflows/ what GitHub runs
deploy/                        the Dockerfile, a server's compose.yml, its install.sh and what the containers mount
docs/                          the docs and their Rspress site; a new page needs a line in rspress.config.ts
  dashboard/                   what each page of the dashboard does; change it with the page
scripts/qa/                    scripts that check the running app in a browser; each file's head says how
```

- **The Engine's folders:** every root folder but `Infrastructure` is a slice. A slice's root holds its
  `<Slice>Configuration.cs` and the contracts and services others call; the rest goes into folders by kind
  (`Endpoints`, `Events`, `Options`) or topic (`Crawls`, `Webhooks`). An operation is singular (`Scrape`), a collection
  plural (`Jobs`). No folder name ends in "-ing" or abbreviates. Namespace = folder.
- **The dashboard's folders:** a slice's root holds only its `<Slice>Configuration.cs`; the rest goes into folders by
  kind (`Options`, `ValueObjects`, `Formats`). No folder name ends in "-ing" or abbreviates ("Auth").
- **A new slice** of the Engine has a `<Slice>Configuration.cs` with an `Add<Slice>()` that registers its own
  Marten types and Wolverine rules, and a line in the Engine's `EngineConfiguration.cs`. Copy `Status`.
- **A new page** is a `@page` component in `Components/<Slice>/`, with an entry in `Common/Navigation/NavEntries.cs` if
  the sidebar shows it.
- **A board** of `Crawlstone.Dashboard` takes what it reads as a parameter, never by injection, since another host shows
  each customer only their own. It links to other pages as `./jobs`, because a host may lie below a path. The page in
  `src/Crawlstone/Components/` has the route, the rights and the Engine's readers.
- **A new test** goes to `Crawlstone.Engine.Tests` when it is about a key, an API or a service, to
  `Crawlstone.Ui.Tests` for a design system component, and to `Crawlstone.Tests` for a page, a session or the whole
  product. `Crawlstone.Tests` mirrors the dashboard's folders; its `Infrastructure/` tests the Engine's. Two projects
  that need the same helper each have their own copy.

## House idioms

Convention tests check most of these, and a failure says what to do.

- **Slices** talk through events, messages and contracts, never through each other's internals.
- **Endpoints** are Wolverine.HTTP methods, one `<Name>Endpoint` class per file. Each API endpoint names
  `[Authorize(Policies.Api)]`, or `[AllowAnonymous]` with the reason. Errors are problem+json.
- **Event-source** jobs, API keys and settings; plain documents elsewhere. Work that must survive a restart is a
  Wolverine message.
- **Time and ids** come from `TimeProvider` and `Ids`.
- **C#:** a second top-level type in a file starts with the file's name, as a validator under its model. Records for
  values, guards first, `is null`, 120 columns. A comment is one line that says why.
- **Extensions:** `extension` blocks for behavior on a type. Setup (`IServiceCollection`, `WebApplication`,
  `StoreOptions`) takes plain `this` methods.
- **Settings** are an options class with an `<Options>Validator` beside it, registered with
  `services.AddOptionsWithFluentValidation<T>(T.Section)`. Its messages name the whole key. A section
  is one word without "-ing" and its settings lie directly in it, or `OIDC_CLIENT_ID` doesn't find `Oidc:ClientId`.
  Two classes may share a section. Add a line to `.env.example` and a row to `docs/configuration.md`.
- **Validation** is FluentValidation. A rule that several validators share is an extension method, as `KeyName()` in
  `ApiKeyRules`. A form's model lies in `<Slice>/Forms/` with its validator under it, which the dashboard finds by
  itself; `Form Model` and `FormField For` do the rest. The Engine checks again and `Form.Show` shows its refusal.
- **The dashboard edits** only sections registered with `AddEditableSection<T>`. Their stored values are a
  configuration source, so read them through `IOptionsMonitor<T>`: `IOptions<T>` keeps the value from the start.
- **Telemetry** sources are named `Crawlstone.<Slice>`. No log, span or metric holds a secret, a URL or a host.
- **UI:** semantic tokens, scoped CSS, own components, no third-party library but Blazilla. Icons are Lucide: add the
  name to `icons.txt`, then run `scripts/generate_icons.py`.
- **A component's C#** is split by who uses it. `@code`, at the end of the `.razor`, has what the UI touches:
  parameters, injections, the data it loads, and the methods it calls, which orchestrate named steps. The steps, once
  they are more than a few lines, and an enum of that component alone go to its `.razor.cs`, as does what a source
  generator needs (`[GeneratedRegex]`, `[LoggerMessage]`). A small component is `@code` alone; no component has one
  huge block, or all its C# in the `.razor.cs`.
- **`Components/` holds no other `.cs`.** What several components share or a test drives goes to the root slice or
  `Common/`.
- **Tests** are named `Given_<state>_<outcome>` and take data from `Data`, waits from `Timeouts` and the token from
  `Ct`. Every endpoint has an Alba test, every page state a bUnit test. Never skip or weaken a test.

## Docs

One fact lives in one place, and shorter wins. Before you add a line, ask whether the code, a test or a setting's own
help already says it.

- **Never commit** plans, reports, ledgers, review notes or screenshots. They go to `.context/`, which Git ignores.
  The one exception is the README's `docs/public/activity-dark.png`, which only `scripts/qa/readme-shot.js` writes.
- **Something surprising** about the code goes into the `CLAUDE.md` beside it: what bites, and what to do instead, in
  one or two sentences. Remove it when the code no longer bites.
- **A decision** gets a row in `docs/architecture.md`, an open point a row in `docs/backlog.md`. Delete the row once
  it is settled.
- **Write plainly:** common words, short sentences, the point first, no filler, no history ("since", "no longer").

## Commits

- `<Past-tense verb> <file or feature>, <what changed>`, at most 72 characters. A body only for the reason.
- One logical change per commit, staged by pathspec. Never `git add -A` or `--no-verify`.
- Work lands on `main`: `git pull --rebase origin main`, then push. No pull requests, no force-push.

## Traps

Each area has a `CLAUDE.md` with what bites there. Claude Code loads it once you open a file in that folder. From
elsewhere, as in a feature's tests or pages, read it yourself:

| You change | Read |
|---|---|
| host, Marten, indexes, audit, data protection, shutdown | `CLAUDE.md` in `src/Crawlstone.Engine/Infrastructure/`: `Http`, `Settings`, `Shutdown`, `Critterstack` |
| fetching, Chrome, actions | `src/Crawlstone.Engine/Fetch/CLAUDE.md` |
| proxies, `Fetch/Http`, `Fetch/Robots` | `src/Crawlstone.Engine/Proxies/CLAUDE.md` |
| markdown, main content, PDF, Word | `src/Crawlstone.Engine/Content/CLAUDE.md` |
| jobs, crawls, webhooks | `src/Crawlstone.Engine/Jobs/CLAUDE.md`, for addresses and sitemaps `Map/CLAUDE.md` |
| `/v2`, search, the language model, settings | `CLAUDE.md` in `Firecrawl`, `Search`, `Extraction`, `Settings` |
| the build, workflows | `build/CLAUDE.md` |
| pages, components, boards | `src/Crawlstone/Components/CLAUDE.md`, `src/Crawlstone.Ui/CLAUDE.md` |

These hold everywhere:

- **The path decides who may call.** On `/api`, `/v2`, `/files` and `/openapi` only a key counts, elsewhere only a
  session. Development's fake admin hides a missing policy that production answers with 401.
- **Never fetch a user's URL with your own `HttpClient`.** `IPageFetcher` checks every address it dials.
- **A changed `/api/v1` contract** fails `OpenApiTests`. Run it with `ACCEPT_SNAPSHOTS=1`, read the diff of
  `openapi.v1.json` and commit it.
- **`QueueSqlCommand` with a `select`** shifts the results Marten reads (`InvalidCastException`). Queue only commands
  that return no rows.
- **Postgres refuses U+0000 in jsonb.** `ContentReader` and `MetadataText` strip it; text that arrives another way
  must lose it too.
- **An outbox message can run before its sender's handler ends.** Code that drops a "second" message for the same thing
  loses the next one; `RunningPages` lets it wait.
- **Wolverine binds a `[FromQuery]` record through its constructor only.** `init` properties don't compile.
- **A document with an `ExpiresAt`** needs an index on it and `services.AddRetention<T>(...)`. The sweep deletes it.
- **A meter that tags hosts** needs a row in `MetricTags`.
- **`docker compose up -d` in a worktree** recreates the shared SearXNG with that worktree's settings.
