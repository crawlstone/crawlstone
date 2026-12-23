# Crawlstone stack research

Researched 2026-12-21 for the plan of Crawlstone. Nothing here was built or run. Versions come from the NuGet API, APIs
from the package XML docs, the vendor docs and the local clones.

Tags: **[verified]** checked in a package, doc or source file; **[knowledge]** general knowledge, check before
relying on it; **[verify]** open, settle with a spike or a test.

Paths: `O/` = `/home/user/outreach/`, `OS/` = `O/src/Outreach.Server/`, `OT/` =
`O/tests/Outreach.Server.Tests/Testing/`, `TS/` = `/home/user/Typeshift/`. Outreach modules map to Crawlstone features.

## 0. Versions and decisions

| Package | Use | Latest | Note |
|---|---|---|---|
| .NET SDK | 11.0.100, `rollForward: latestFeature` | | `O/global.json`, test runner `Microsoft.Testing.Platform` |
| Marten | **9.64.2** (last 9.x, 2026-12-20) | 10.5.0 | 9.x targets net9/net10, runs on net11; Outreach pins 9.63.0 |
| WolverineFx, .Http, .Marten, .RuntimeCompilation | **6.68.4** (last 6.x) | 7.2.0 | 6.68.4 needs Marten >= 9.58; 7.x needs Marten >= 10.3.1 |
| Alba | **9.0.1** (not 8) | 9.0.1 | net10/net11, Mvc.Testing 11.0.0; 8.5.3 stops at net10 |
| xunit.v3 | 4.0.4 | 4.0.4 | MTP v2 by default |
| bunit | 2.15.2 | 2.15.2 | net8 to net11 |
| Testcontainers.PostgreSql | 4.17.0 | | image `pgvector/pgvector:pg18` or plain `postgres:18` |
| Typeshift | 1.0.0-beta.1 (2026-12-18, `--prerelease`) | | net11.0 only, M.E.AI >= 10.11.1, MIT |
| Microsoft.Extensions.AI, .OpenAI | **10.11.1** (what Typeshift builds against) | 11.1.0 | 11.x with Typeshift is unverified |
| FluentAssertions | `[7.2.2]` pinned | | 8 changed license |
| Bogus | `[35.6.5]` | | |
| Npgsql / OpenTelemetry | 9.0.4 / 1.21.0 | | as `O/Directory.Packages.props` |
| Microsoft.AspNetCore.Authentication.OpenIdConnect | 11.0.0 | | |

- The brief's Marten 9 + Wolverine 6 is still sound, but **martendb.io and wolverinefx.net now describe 10.x and
  7.x**. Agents must not copy 7-only APIs or defaults (section 3, "Traps").
- Upgrade Marten and Wolverine together or not at all.
- Alba: the brief says 8; use 9.0.1. Outreach already runs 9.0.0 on net11.

## 1. Outreach patterns to copy

### 1.1 Build setup

- Copy `O/Directory.Build.props`: net11.0, Nullable, ImplicitUsings, `LangVersion latest`, TreatWarningsAsErrors,
  `AnalysisLevel latest`, EnforceCodeStyleInBuild, central package management.
- Copy `O/Directory.Packages.props`, `O/global.json`, `O/.editorconfig`, `O/BannedSymbols.txt`
  (`Microsoft.CodeAnalysis.BannedApiAnalyzers` 5.6.0). It bans `DateTime.Now/UtcNow`, `Stopwatch`,
  `Guid.NewGuid()`, `Guid.CreateVersion7()` without a time and `Task.Delay` without a `TimeProvider`.
- Ids: `Guid.CreateVersion7(time.GetUtcNow())`, see `OS/**/Ids.cs`.
- Run heavy builds under `flock -o /tmp/crawlstone-build.lock` when agents work in parallel (without `-o` the compiler
  server keeps the lock).

### 1.2 Feature registration

- Files: `OS/Infrastructure/Modules/{IModule,ModuleBuilder,ModuleRegistration,ModuleKeys,RegisteredModule}.cs`.
- `public sealed class XModule : IModule { public void Register(ModuleBuilder module) }`, one line each in
  `Program.cs`: `builder.Services.AddModule<XModule>()`.
- `ModuleBuilder`: `Services`, `Key`, `ConfigureMarten(Action<StoreOptions>)`, `Mask<TEvent>(Func<TEvent,TEvent>)`
  (Marten `AddMaskingRuleForProtectedInformation`). `AddModule` registers the records of the feature's `Events`
  namespace with `options.Events.AddEventTypes`.
- Layout `Features/<Feature>/{<Feature>Module.cs, Events/, Messages/, ...}`. Features talk only through `Events` and
  `Messages`; convention tests `ModuleConventionTests`, `ModuleRegistrationConventionTests` enforce it.
- Program.cs shape: `builder.AddCrawlstoneInfrastructure(); AddModule lines; app.MapCrawlstoneInfrastructure();`
  `return await app.RunJasperFxCommands(args);` (keeps `db-apply`, `codegen`, ... CLI verbs).
- Infrastructure registration uses C# 14 `extension(WebApplicationBuilder builder)` blocks
  (`OS/Infrastructure/Hosting/InfrastructureRegistration.cs`).
- Crawlstone's slice folders match this; Crawlstone has one host, so no Server/Client/Contracts split.

### 1.3 Marten configuration

File `OS/Infrastructure/Persistence/PersistenceRegistration.cs`:

- `NpgsqlDataSource` singleton built with `UseLoggerFactory`.
- `services.AddMarten(o => ...).UseNpgsqlDataSource().UseLightweightSessions()`
  `.AddAsyncDaemon(DaemonMode.Solo).IntegrateWithWolverine()`.
- `if (migration.OnStartup) marten.ApplyAllDatabaseChangesOnStartup()`, `options.AutoCreateSchemaObjects`.
- `Events.MetadataConfig.{CorrelationIdEnabled,CausationIdEnabled,HeadersEnabled,UserNameEnabled} = true`.
- An `IConfigureMarten` with a redacting logger hides parameter values (`RedactedMartenLogger.cs`); Npgsql log
  level `Warning` in appsettings.
- `SchemaMigration.cs`: Development is `AutoCreate.CreateOrUpdate` + apply on startup, otherwise `AutoCreate.None`.

### 1.4 Wolverine configuration

File `OS/Infrastructure/Messaging/MessagingRegistration.cs`, inside `builder.Host.UseWolverine(options => ...)`:

- `options.ApplicationAssembly = typeof(Program).Assembly` (under test the entry assembly is the test project).
- `options.Durability.DrainTimeout`; `options.AutoBuildMessageStorageOnStartup = migration.AutoCreate`.
- `Policies.AutoApplyTransactions()`, then `Policies.Add<HttpMetadataPolicy>()` (order matters),
  `Policies.UseDurableLocalQueues()`, `Policies.UseDurableOutboxOnAllSendingEndpoints()`.
- `EnableRelayOfUserName = true`; an envelope rule copies request origin headers. Wolverine reserves the header
  names `source` and `conversation-id`, so prefix your own (`crawlstone-source`).
- `Policies.AddMiddleware(typeof(MessageMetadataMiddleware), filter)`, `PublishFaultEvents()`.
- Codegen: `WolverineFx.RuntimeCompilation` referenced (required for Dynamic mode since 6.0). Static codegen with
  `codegen write` is optional later; Outreach did not do it.
- Codegen refuses services registered by transient lambdas (typed `HttpClient`):
  `InvalidServiceLocationException`. Register a singleton over a named client, or allow one type with
  `options.CodeGeneration.AlwaysUseServiceLocationFor<T>()` (`OS/Infrastructure/Http/HttpRegistration.cs` does it
  for `IAuthorizationService`).

### 1.5 HTTP, validation, problem details

- `OS/Infrastructure/Http/HttpRegistration.cs`: `AddWolverineHttp()`, `AddProblemDetails()`,
  `AddExceptionHandler<PageExceptionHandler>()`, `AddExceptionHandler<ConflictProblemHandler>()`.
- Pipeline order: `UseForwardedHeaders`, correlation, `UseExceptionHandler`, `UseStatusCodePages`, body size limit,
  `UseAuthentication`, `UseAuthorization`, `UseAntiforgery`, session antiforgery, `MapWolverineEndpoints`.
- `ConflictProblemHandler.cs`: 409 problem+json for `EventStreamUnexpectedMaxEventIdException`,
  `StreamLockedException`, `ConcurrencyException`, `ExistingStreamIdCollisionException`.
- Endpoints are static classes with `[WolverinePost(Routes.X)]` and `[Authorize(Policy=...)]`; writes use
  `[WriteAggregate]` with a command `Version`, return `(IResult, Event, OutgoingMessages)`, validate by returning
  `Results.Problem(problem)` (`OS/Features/Brand/Signatories/SignatoryEndpoints.cs`).
- List endpoints: keyset `?after=&limit=` (1 to 200, default 50), bad input gives 400 problem+json. Helper
  `OS/Features/Audit/KeysetPage.cs` (read size+1, derive `next`).
- `CorrelationMiddleware.cs`, `LimitedRequestBody.cs`, `RequestBodyLimitMiddleware.cs` in the same folder.
- Count-then-insert under a lock (same file as the signatory endpoints):
  `await session.BeginTransactionAsync(ct);`
  `await session.QueryAsync<int>("select 1 from pg_advisory_xact_lock(?)", ct, key);` then query and append; the
  auto transaction commits.

### 1.6 Auth

Files in `OS/Infrastructure/Authentication/`: `AuthenticationRegistration`, `AuthenticationSchemes`,
`SessionTicketStore`, `SessionCookieEvents`, `SessionAntiforgeryMiddleware`, `IdentityProviderEvents`,
`IdentityProviderOptions`, `IdentityClaims`, `PrincipalActorResolver`, `LocalUrls`.

- Cookie scheme `__Host-...-session` (HttpOnly, SameSite Lax, Secure always, 8 h sliding, 12 h cap).
- OIDC: `UsePkce`, `MapInboundClaims=false`, `ResponseType=code`, `CallbackPath=/signin-oidc`,
  `SignedOutCallbackPath=/signout-callback-oidc`, `SaveTokens`, `RemoteSignOutPath` empty.
- `AddPolicyScheme` for the challenge with `ForwardDefaultSelector`: page request goes to OIDC, API request gets
  401. "Page" = GET/HEAD outside `/api` (`PageRequests.cs`); Crawlstone also excludes `/v1`, `/v2`, `/_blazor`.
- `SessionCookieEvents` turns `RedirectToLogin/AccessDenied` into 401/403.
- Server-side ticket store: `SessionTicket` document, id = SHA-256 of the key, ticket protected with
  `IDataProtector`, expired rows removed with `DeleteWhere`.
- Options bound from `IdentityProvider` with `ValidateDataAnnotations().ValidateOnStart()`.
- Group claims (Authentik): `OS/Infrastructure/Authorization/{AuthorizationRegistration,PermissionGrants,
  PermissionGrantOptions,PermissionPolicyProvider,PermissionCatalog,AnonymousRoutes}.cs`. An
  `IClaimsTransformation` maps `groups` values with a prefix (`outreach:`) to permissions, wildcards `*` and
  `module:*`; `FallbackPolicy` = signed in. Crawlstone: prefix `crawlstone:`, probably just `crawlstone:admin` and `crawlstone:user`.
- Antiforgery header `X-XSRF-TOKEN` for cookie-signed mutations only.
- **Dev sign-in**: no in-app dev login. A `navikt/mock-oauth2-server` 7.0.2 container with users in
  `O/tools/compose/mock-oidc.json`; tests use Alba's authentication stub. Authentik setup: `O/docs/deploy/authentik.md`.
  Design notes: `O/docs/wp/f2.md`.

### 1.7 Data Protection keys and secrets

- `OS/Infrastructure/DataProtection/{DataProtectionRegistration,MartenXmlRepository,KeyProtectionOptions,
  KeyProtectionValidation}.cs`: `SetApplicationName`,
  `AddOptions<KeyManagementOptions>().Configure<IDocumentStore>((o, store) => o.XmlRepository = new
  MartenXmlRepository(store))`, `Schema.For<DataProtectionKey>()`, `ProtectKeysWithCertificate` +
  `UnprotectKeysWithAnyCertificate`. Outside Development a certificate is required. `IXmlRepository` is
  sync-over-async.
- Secrets at rest (LLM keys, proxy passwords): Outreach has one pattern, `IDataProtectionProvider
  .CreateProtector("<purpose>")` + `Protect/Unprotect` (`SessionTicketStore.cs`). Reuse with purposes
  `Crawlstone.ProviderKey`, `Crawlstone.ProxyPassword`. Never put them in events; store them on plain documents.
- API keys are not secrets to decrypt: store only a SHA-256 hash plus a display prefix.

### 1.8 Audit log from events

Design `O/docs/wp/f5-design.md`; code `OS/Infrastructure/Audit/` and `OS/Features/Audit/`.

- Async raw `IProjection` `AuditProjection`: one `AuditEntry` per event, id = global event sequence (keyset).
- Describers are pure `Func<TEvent, EventDescription>` with resx sentences; `DescriberConventionTests` require a
  describer or `NotAudited<T>` for every event.
- Composite indexes `(filter, id)` through `AuditEntryIndexesAttribute` (a `MartenAttribute` using
  `DuplicateField` + `AddIndex`).
- Actor model: `OS/Infrastructure/Metadata/Actor.cs` (user, API key, system).
- Crawlstone: audit only configuration and key events (who changed settings, created a key). Request logs are not audit.

### 1.9 Live updates

- Outreach: SSE `GET /api/live?topics=` (`OS/Infrastructure/Live/{LiveEndpoint,LiveHub,LiveReplayBuffer,LiveTopic,
  ILivePublisher}.cs`, client `Shell/Live/LiveChannel.cs`) because it is WebAssembly.
- Crawlstone (interactive server): keep `ILivePublisher` + an in-process singleton hub; components subscribe, call
  `InvokeAsync(StateHasChanged)` and unsubscribe in `Dispose`. No SSE for the UI. SSE or webhooks only for API
  consumers. More than one instance would need Postgres `LISTEN/NOTIFY`.

### 1.10 Health and telemetry

- `OS/Infrastructure/Health/{HealthRegistration,PostgresHealthCheck}.cs`: live (predicate false) and ready (tag
  `ready`, 5 s timeout), anonymous GET/HEAD, `/api/health`, `/api/health/ready`.
- `OS/Infrastructure/Telemetry/{TelemetryRegistration,OutreachMeter,OutreachInstruments,ExceptionRedaction,
  ConnectionStringRedaction,QueryStringRedaction}.cs`: OTel traces, metrics, logs; sources `Marten`, `Wolverine`;
  meters `Wolverine:*`, `Marten`, `System.Runtime`, Npgsql, AspNetCore; `UseOtlpExporter` only when
  `OTEL_EXPORTER_OTLP_ENDPOINT` is set; Marten `TrackConnections = Normal`.
- Redaction matters more in Crawlstone: scraped URLs carry tokens in query strings.

### 1.11 Test fixtures and bases

| File under `OT/` | What |
|---|---|
| `Fixtures/PostgresServer.cs` | assembly fixture, one container, `max_connections=1000`, `fsync=off`, database per fixture, `CutOffAsync` |
| `Fixtures/FixtureBase.cs` | `JasperFxEnvironment.AutoStartHost = true`, `AlbaHost.For<Program>`, `UseSetting` overrides, `RunWolverineInSoloMode`, log recorder, `FakeTimeProvider`, stubbed `HttpClient`s, Alba `AuthenticationStub` |
| `Bases/TestBase.cs` | `AggregateId`, `Given`, `GivenBy`, `FetchStreamAsync`, `LoadAsync`, `WaitForNonStaleProjectionDataAsync` (empty-store check), `TrackActivity().Timeout`, `TrackedHttpCall`, `RouteFaultsOf<T>` |
| `Bases/UnitTestBase.cs`, `Data/{TestDataCollection,TestFaker,TestValue}.cs`, `Timeouts.cs`, `Assertions/` | shared helpers |
| `Features/{Memos,Authors,Palettes}` | test-only modules that exercise infrastructure |

- `xunit.runner.json` `longRunningTestSeconds: 60`; csproj `OutputType Exe`, `IsTestProject`, global usings.
- Client bUnit base `O/tests/Outreach.Client.Tests/Testing/Bases/ClientTestBase.cs`: derives `BunitContext`,
  initializes services once before the first render, `JSInterop.Mode = Loose`, `SetRendererInfo`,
  `FakeTimeProvider`. Crawlstone uses `SetRendererInfo(new RendererInfo("Server", isInteractive: true))`.
- E2E with axe: `O/tests/Outreach.E2E/`. Crawlstone has one `src/Crawlstone.Tests`; keep slice folders and `Testing/` inside it.
- Convention tests worth porting early: endpoint policy, write aggregate, module boundaries, source conventions.

## 2. UI: what to port from `O/src/Outreach.Ui`

### 2.1 Components and dependencies

| Group | Files | Depends on |
|---|---|---|
| Primitives | `UiComponentBase` (Class, AdditionalAttributes, throws on unknown capitalized parameter), `ElementIds`, `ElementReferenceExtensions`, `EnumExtensions`, `Tone`, `FieldContext`, `DeclaredParts`, `PartsEnd`, `Deferred`, `PartsUnreadableException`, `PreventedKeys`, `KeyboardEventArgsExtensions`, `StableFragment` | `keyboard.js` for PreventedKeys |
| Foundations | `Icon` (+`IconGlyphs.cs` generated, `IconName`, `IconSize`, `icons.txt`), `Spinner`, `Button` (+enums), `IconButton`, `Avatar`, `Kbd`, `KbdGroup`, `Logo`, `Progress`, `Skeleton`, `StatusDot` | Spinner uses Icon; Button uses Spinner; IconButton uses Button, Icon |
| Forms | `FormControlBase`, `FormValueControlBase`, `FormField`, `Input`, `InputType`, `Textarea`, `Select`, `Checkbox`, `Switch`, `RadioGroup`, `RadioGroupItem` | ElementIds, FieldContext; FormControlBase is base of Checkbox, Switch, FormValueControlBase (Input, Select, Textarea, RadioGroup, Combobox) |
| Overlays | `ModalBase` (Dialog, Sheet, CommandPalette), `PopoverBase` (DropdownMenu, Popover), `Combobox`, `Tooltip`, `ToastService`, `ToastRegion`, `Toast`, `ToastMessage`, `OverlayModule` | `overlay.js`; ModalBase embeds ToastRegion; Dialog/Sheet/Toast/Combobox use IconButton; DropdownMenu/CommandPalette use KbdGroup, PreventedKeys |
| Navigation | `Breadcrumbs`+`BreadcrumbItem`, `Sidebar`/`SidebarGroup`/`SidebarItem`, `SplitPane` (+Gauge/Ruler), `Stepper`/`Step`, `Tabs`+`TabItem`, `TaskList` | SidebarItem uses Tooltip; Sidebar uses IconButton; Breadcrumbs/Tabs use DeclaredParts; Tabs/SplitPane use PreventedKeys |
| DataDisplay | `DataTable` (+`Column`, `KeysetPageCache`, page/request/sort types), `CodeBlock`+`ClipboardModule`, `DiffView`/`LineDiff`, `EmptyState`, `FileTree`, `RelativeTime`, `Timeline` | DataTable uses Button, Skeleton, EmptyState, Icon, DeclaredParts/Deferred; CodeBlock uses IconButton, `clipboard.js` |

- Also: `Resources/{DataDisplay,Foundations,Navigation,Overlays}Strings.resx` (csproj `StronglyTypedLanguage`
  trick), `OutreachUiServiceCollectionExtensions.AddOutreachUi()` (`TryAddSingleton(TimeProvider.System)`,
  `TryAddScoped<ToastService>`).
- csproj references only `Microsoft.AspNetCore.Components.Web`; **remove `SupportedPlatform browser`**.
- Port order for Crawlstone: Primitives, Icon/Spinner/Button/IconButton, forms, EmptyState/Skeleton/StatusDot,
  DataTable, ModalBase+Dialog+Sheet+Toast, DropdownMenu/Tooltip, Sidebar/Tabs/Breadcrumbs, CodeBlock. Skip until
  needed: FileTree, SplitPane, DiffView, Timeline, Stepper, TaskList, CommandPalette (brief permitting).
- Crawlstone has one host: place them in `src/Crawlstone/Ui/` (namespace = folder) and take the Outreach wwwroot along.

### 2.2 Tokens, CSS, fonts, icons

- `wwwroot/css/outreach-ui.css` imports `tokens.css`, `fonts.css`, `base.css`, `utilities.css`.
- `tokens.css` is the only file with raw values. Layer 1: brand `--wb-*` plus slate and state hues. Layer 2:
  shadcn-style semantic names using `light-dark()`. `--font-sans: "Space Grotesk"`, `--font-mono: "JetBrains Mono"`,
  4 px spacing grid, control sizes, `--radius: 10px`.
- `fonts.css`: self-hosted variable woff2 (latin, latin-ext) for both fonts, OFL.
- `utilities.css`: `.sr-only .tabular-nums .truncate .mono`. Components use scoped `.razor.css`, variants as
  `data-*` attributes, no CSS nesting.
- Icons: lucide subset generated by `O/tools/icons/generate_icons.py` (lucide-static 1.71.0) from `icons.txt`.
- JS: `js/{keyboard.js,overlay.js,clipboard.js}`; overlays use CSS anchor positioning, `popover`, `<dialog>`.
- App.razor preloads `_content/Outreach.Ui/fonts/space-grotesk-latin.woff2` and links CSS via `@Assets[...]`;
  in Crawlstone the paths lose `_content/...` if the files live in the host.
- Design notes: `O/docs/wp/f3-design.md` (design system), `f4-design.md` (shell).

### 2.3 Brand (`/home/user/brand`)

| Token | Hex | Use |
|---|---|---|
| ink | `#0F172A` | text, dark surfaces |
| red | `#EF3340` | small accents only |
| paper | `#FFFFFF` | background |
| slate | `#64748B` | secondary |

- Files: `brand/tokens/colors.{css,json,scss}`. Font Space Grotesk 400 to 700; wordmark bold 700 lowercase,
  letter-spacing -0.01em. `logo/` (icon, wordmark, stacked, -white, -on-ink), `favicon/`, guidelines PDF. Docs and
  tokens CC BY 4.0, marks trademarked.
- Muted text needs contrast: Outreach uses `color-mix()` of slate 80% and slate-600, not raw slate.

### 2.4 Theme switching

- `:root { color-scheme: light dark }`, `data-theme="light|dark"` on `<html>` overrides the system.
- Cookie (`__Host-outreach-theme`) read server side so the first paint is right:
  `OS/Infrastructure/Rendering/{ThemeCookie,ThemeEndpoint}.cs` (PUT sets the cookie). Works unchanged for Blazor
  Server; the switch calls JS to set the attribute and the endpoint to persist.

### 2.5 WebAssembly versus interactive server

- Scoped services live per circuit. Do not keep an `IDocumentSession` in a component or circuit scope; open a
  session per operation (`IDocumentStore.LightweightSession()` or `IMessageBus`).
- Drop `ApiClient`, prerender guards and `AuthenticationStateSerialization`; components call services directly.
- Use `AddCascadingAuthenticationState` and a `RevalidatingServerAuthenticationStateProvider`; no `HttpContext` in
  interactive components. Cookies (theme, login, logout) only through HTTP endpoints or forms with antiforgery.
- Either `new InteractiveServerRenderMode(prerender: false)` or `[PersistentState]` to avoid double loading.
- JS interop fails during prerender and after disconnect; the Ui modules already catch `JSException` and
  `JSDisconnectedException`.
- Pointer and keyboard events cost a SignalR round trip (SplitPane drag, highlight on `onpointermove` in menus).
- Authorization must be checked in services or pages (`[Authorize]`), not only by hiding UI: a circuit outlives a
  revoked session until revalidation.
- Behind Traefik: WebSockets must pass; more than one instance needs sticky sessions.

## 3. Marten 9 and Wolverine 6

### 3.1 Marten: events and projections

- Default append mode is `EventAppendMode.QuickWithServerTimestamps` (`opts.Events.AppendMode`; `Rich` is the
  other). In quick mode inline projections see `IEvent.Version`/`Sequence` as 0 for appends to existing streams
  (except single-stream document revision), so count versions in the read model. [verified, also O/AGENTS.md]
- Expected version checks work in all modes. Concurrent appends lock the `mt_streams` row.
- `FetchForWriting<T>(id[, version], ct)` for command handling, `FetchForExclusiveWriting` for row locks,
  `FetchLatest` for reads. Example `OS/Features/Brand/Sections/BrandSectionWrites.cs`.
- Stream identity: default Guid. `opts.Events.StreamIdentity = StreamIdentity.AsString` is store-wide; keep Guid
  and use v7 ids.
- Lifecycles: `ProjectionLifecycle.Inline` (read-your-writes; use for job status), `Async` (daemon; audit,
  statistics), `Live` (on demand). `UseMandatoryStreamTypeDeclaration` is a good guard.
- Archiving: `session.Events.ArchiveStream(id)` or append the `Archived` event; appending to an archived stream
  throws `ArchivedStreamException`. **ArchiveStream plus an append in one session fails**: append `Archived`.
  `opts.Events.UseArchivedStreamPartitioning = true` gives hot and cold partitions.
- What to event-source in Crawlstone: job lifecycle, settings, API keys, webhooks. Not request logs, pages, caches.

### 3.2 Request logs: partitioning and retention

- `Schema.For<RequestLog>().PartitionOn(x => x.Timestamp, p => p.ByRollingRange(PartitionPeriod.Daily or Monthly,
  ..., timeProvider))`; `PartitionPeriod` is `Weasel.Core.Partitioning`. Also `ByRange`, `ByList`, `ByHash`,
  `ByExternallyManagedRangePartitions`. [verified in 9.64.2 XML; exact argument meaning: verify]
- `store.Advanced.ApplyRollingPartitionsAsync(ct)` creates partitions ahead and drops aged ones (runs on startup
  when changes are applied on startup; a DEFAULT partition catches overflow). Also `RollPartitionsForwardAsync`,
  `DropAgedRollingPartitionsAsync`. Crawlstone needs a daily timer calling it, and DDL rights on the database user.
- Dropping a partition is far cheaper than deleting rows. Partition from day one; converting later is painful.
- `DeleteWhere<T>(predicate)`, `HardDeleteWhere`, `UndoDeleteWhere`; soft delete via `Schema.For<T>().SoftDeleted()`.
  `DeleteWhere` has no limit: for batches use `session.QueueSqlCommand("delete ... where id in (select id ...
  limit ?)", n)`.
- **No built-in document expiry or TTL** (nothing in the XML docs or llms index). Write a sweeper
  (`BackgroundService` or scheduled message) or use rolling partitions.

### 3.3 Querying, indexes, cleaning, locks

- Keyset paging: `Where(x => x.Id < cursor).OrderByDescending(x => x.Id).Take(n + 1)` with v7 or sequence ids;
  `ToJsonPageByCursorAsync` exists in 9.64.2. `ToPagedListAsync` is offset based. Synchronous queries are not
  supported.
- LINQ limits [knowledge]: no general joins (`Include` only), limited `GroupBy` and aggregation, some expressions
  throw at runtime. Fall back to `session.QueryAsync<T>(sql, ct, params)` or `AdvancedSql`. Test every query
  against real Postgres.
- Indexes: `.Index(x => x.Prop)`, `.Duplicate(x => x.Prop, pgType:, notNull:, configure:)`, `.UniqueIndex(...)`,
  `GinIndexJsonData()`, `GinIndexJsonDataMember(x => x.Member)`; composite via `Index` with several members or the
  attribute pattern of 1.8. Duplicated columns for every filtered or sorted field of a large table.
- Tests: `await host.CleanAllMartenDataAsync()`, `store.Advanced.Clean.DeleteAllDocumentsAsync /
  DeleteAllEventDataAsync / CompletelyRemoveAllAsync`, `store.Advanced.ResetAllData()`
  (`DeleteAllEventData` leaves documents). Outreach prefers one database per fixture and does not wipe.
- Advisory locks: `pg_advisory_xact_lock` inside `session.BeginTransactionAsync` (1.5).

### 3.4 Large content (cached HTML, markdown, screenshots)

Recommendation: **metadata as a Marten document, bodies in a plain table**.

- Weasel `Table` added via `options.Storage.ExtendedSchemaObjects.Add(table)` (pattern
  `OS/Features/Notifications/NotificationTables.cs`): `key text/bytea PK, content bytea (gzip/zstd),
  content_type, size, created_at, expires_at` with an index on `expires_at`.
- Write with `QueueSqlCommand` so it commits with the session; read with `NpgsqlDataSource` (pattern
  `InboxStore.cs`).
- Not jsonb (base64 bloats screenshots by a third and rewrites large TOAST values), not `FlatTableProjection`
  (it projects event fields to columns), never in events (immutable, cannot expire).
- Expiry by sweeper, or partition by day if volume is high.
- Alternative later: file or S3 storage behind an `IContentStore` interface.

### 3.5 Schema in production

- Outreach: `AutoCreate.None` + deploy step `dotnet run -- db-apply`; `db-patch patch.sql -d marten://store/` and
  `-d wolverine://messages/main`; `db-assert`.
- Crawlstone is a self-hosted single container: **recommend apply on startup by default**
  (`ApplyAllDatabaseChangesOnStartup`, `AutoCreate.CreateOrUpdate`, also `AutoBuildMessageStorageOnStartup`),
  with a config switch to `None` for operators who migrate themselves. Custom tables follow the same setting.

### 3.6 Wolverine 6 essentials

Verified in 6.68.4 XML: `DurabilityMode.{Solo, Balanced, MediatorOnly, Serverless, ServerlessWithOutbox}`,
`MaximumParallelMessages`, `UseDurableLocalQueues`, `MessagePartitioning`
(`PublishToPartitionedLocalMessaging`, `UseInferredMessageGrouping`), `DeadLetterQueueExpiration(+Enabled)`,
`InboxStaleTime`, `ScheduledJobPollingTime`, `DefaultExecutionTimeout`, `RunWolverineInSoloMode`,
`IDeadLetters.{QueryAsync, ReplayAsync, DiscardAsync}`.

- **Solo vs Balanced**: Crawlstone is single node, use `DurabilityMode.Solo` (faster startup, no leader election,
  recovers the inbox immediately). `Balanced` only for several instances.
- **Restart**: durable inbox and outbox messages and scheduled messages survive and are recovered. Handlers must be
  idempotent (at least once). Inbox de-duplicates by envelope id within `KeepAfterMessageHandling`.
- **Queues**: local queues run `max(cores, 5)` in parallel, unordered. `LocalQueue("x").Sequential()` or
  `.MaximumParallelMessages(n).UseDurableInbox()`; `LocalQueueFor<T>()`; explicit per-queue settings override the
  global policy; `IConfigureLocalQueue` on the handler. In 6.x a full durable local queue (10,000) makes the
  publisher wait.
- **Per key ordering**: `options.MessagePartitioning.ByMessage<M>(m => key).PublishToPartitionedLocalMessaging(
  "name", slots, t => t.Message<M>())` (`OS/Features/Notifications/NotificationsModule.cs`). One message per group
  at a time; inline retries hold the group, a scheduled retry lets later ones pass; keys can collide on a slot.
- **Retries**: `public static void Configure(HandlerChain chain) =>
  chain.OnException<T>().RetryWithCooldown(...)...ScheduleRetry(...)` (`NotifyHandler.cs`,
  `RecordSignInHandler.cs`); also `Requeue`, `Discard`, `MoveToErrorQueue`, `PauseProcessing`, `WithJitter`, and
  global `opts.OnException<T>()`. Concurrency exceptions are not retried unless configured; they dead-letter.
- **Dead letters**: stored in Postgres; in 6.x kept until replayed or discarded unless expiration is enabled. Show
  a count in the dashboard.
- **Scheduled**: `bus.ScheduleAsync(message, time or delay)`, `OutgoingMessages.Delay(...)`. There is **no cancel
  of a scheduled message in 6.68.4**: handlers check current state and no-op.
- **Timeouts**: `DefaultExecutionTimeout` 60 s, `[MessageTimeout(seconds)]` per handler; take a
  `CancellationToken` and pass it on. Long browser renders need a longer timeout.
- **AutoApplyTransactions**: handlers that use `IDocumentSession` or return events commit once, with the outbox.
- **Sagas**: `Saga` base class, `TimeoutMessage`, `MarkCompleted()`, `IRevisioned`. Fan-in on one saga conflicts
  (docs: 25 parallel parts with retry still dead-lettered several) and pending lists grow quadratically. Avoid for
  crawls.
- **InvokeAsync from HTTP**: `bus.InvokeAsync<T>(command, ct, timeout)` runs inline in the request; only retry and
  cooldown rules apply, no durability. Pass the request's `CancellationToken` linked with the scrape timeout. For
  `/scrape` call a scrape service or `InvokeAsync`; nothing needs a queue.
- **Idempotency**: guard with state (`update ... where state = 'claimed'`, stream version, unique index); do not
  rely on the inbox alone.
- **Batching** (`BatchMessagesOf<T>`) [knowledge]: useful for request log writes; a `Channel<T>` writer is simpler.

### 3.7 Traps: 7.x behavior that 6.x does not have

- Dead letter expiration on by default, user name relay on by default, `RejectUnparseable{Header,Query}Values`
  defaults, 422 for a bad body (6.x answers 400), Static codegen in production, separate chains per handler
  (6.x combines multiple handlers of a message into one chain), `CancelScheduledAsync`, actors.
- 7.x reads `TimeProvider` from the container for scheduling; 6.x does not according to the docs. Outreach's F1
  notes suggest tests where scheduled messages wait for `FakeTimeProvider`. [verify before planning tests on it]

### 3.8 Crawl design (up to 10,000 URLs): recommendation

**Postgres rows are the frontier and the source of truth; messages only do work.**

- Table `crawl_pages` (ExtendedSchemaObjects): `id, job_id, url, host, depth, state
  (queued|claimed|done|failed|cancelled), attempts, not_before`; **unique (job_id, url)**; partial index on
  `(job_id)` where `state in ('queued','claimed')`.
- Events only for the job lifecycle (`CrawlStarted`, `CrawlCancelled`, `CrawlCompleted`, `CrawlFailed`). Not one
  event per page and **no counters on a stream with `FetchForWriting`**: 10,000 concurrent completions on one
  stream means optimistic conflicts, retries and dead letters. No saga for the same reason.
- One dispatcher `BackgroundService` claims work: `update crawl_pages set state='claimed' where id in (select id
  ... for update skip locked limit @n) returning *`, respecting the global, per-job and per-host limits and the
  politeness delay (held in memory).
- It sends `ScrapePage` to a **buffered** local queue `crawl-pages` with `MaximumParallelMessages` (rows already
  give durability). [verify that the explicit `.BufferedInMemory()` wins over `UseDurableLocalQueues`]
- On startup reset `claimed` to `queued` (single node).
- Page completion, **one transaction**: update the page `where state='claimed'` (idempotent), insert discovered
  links `on conflict do nothing`, store the result. Enforce `maxPages` under `select ... for update` on the job row.
- **Exact finish**: `update crawl_jobs set status='completed' where id=@id and status='running' and not exists
  (select 1 from crawl_pages where job_id=@id and state in ('queued','claimed'))`. A parent turns `done` in the
  same commit that inserts its children, so no snapshot shows zero open rows too early; exactly one caller updates
  a row and appends `CrawlCompleted`. Two last completions in parallel can both see the other as still open under
  READ COMMITTED, so lock the job row first (`for update`) or rely on the dispatcher sweep that runs the same
  statement. Do both.
- Cancellation: set the job `cancelled`, mark queued rows `cancelled`, cancel a per-job
  `CancellationTokenSource` for in-flight fetches; handlers check status before writing.
- Retries: `attempts` + `not_before` in the row, not Wolverine scheduled retries.
- Why not partitioned queues per host: concurrency 1 per group only, slot collisions, and a politeness delay would
  block a slot.
- UI counts: `group by state` (cheap at 10k rows). Batch scrape reuses the same tables.

## 4. Wolverine.HTTP

- Binding: the first complex parameter that is not a route or query value is the JSON body; route arguments match
  by exact, case-sensitive name; an unparseable route value gives 404. `[FromHeader(Name = "x")]`, `[FromClaim]`,
  `[FromCookie]` exist. In 6.x an unparseable header binds the default unless `RejectUnparseableHeaderValues`.
- JSON options: Wolverine.HTTP uses the Minimal API options (`builder.Services.ConfigureHttpJsonOptions`), which
  are global. No per endpoint group options are documented. [verify] Plan: one global camelCase configuration,
  `JsonIgnoreCondition.WhenWritingNull`, string enums, which suits Firecrawl's shapes; if a group must differ,
  return a custom `IResult` with its own `JsonSerializerOptions` or write those routes as plain Minimal API.
- Polymorphic `formats` mixing strings and objects (`["markdown", {"type":"json","schema":{...}}]`): a
  `JsonConverter<FormatSpec>` (string gives `{type}`, object gives type plus options) applied with
  `[JsonConverter]` on the type, so it works with any options. `[JsonPolymorphic]` alone cannot read bare strings.
- Unknown members: decide per API (`JsonUnmappedMemberHandling`); compat clients send extra fields, so ignore.
- Middleware: methods named `Before`, `Load`, `Validate`, `Authorize` (+`Async`) on an endpoint class apply to all
  endpoints of the class, so use one endpoint per class. Stop by returning `ProblemDetails` (continue with
  `WolverineContinue.NoProblems`) or `IResult` (continue with `WolverineContinue.Result()`). `[WolverineBefore]`
  marks other names.
- Global: `app.MapWolverineEndpoints(opts => ...)` with `AddMiddleware<T>(filter)`, `AddPolicy<T>()`
  (`IHttpPolicy`), `ConfigureEndpoints`, `RequireAuthorizeOnAll()`,
  `RoutePrefix(prefix, forEndpointsInNamespace:)` / `[RoutePrefix]`,
  `UseDataAnnotationsValidationProblemDetailMiddleware()`, FluentValidation package.
- Problem details: default error shape for validation and Wolverine's own failures. `MapConcurrencyFailuresToConflict`
  / `ConflictProblemDetailsFactory` exist. [verify against 6.68.4]
- Auth: `[Authorize(Policy = ...)]`, `[AllowAnonymous]`, `RequireAuthorizeOnAll`, or
  `ConfigureEndpoints(e => e.RequireAuthorization(...).RequireRateLimiting(...))` filtered by route prefix.
- OpenAPI: `AddOpenApi()` + `MapOpenApi()` (Microsoft.AspNetCore.OpenApi); Wolverine endpoints appear like Minimal
  API ones. Generating the document at build time starts the host: not worth it.
- Tenancy: not needed.

### 4.1 Firecrawl-like error body `{ "success": false, "error": "..." }`

Every error path under `/v1` and `/v2` must produce it; test each one.

| Path | How |
|---|---|
| Validation | `Validate`/`Before` returns `Results.Json(new { success = false, error }, statusCode: 400)` instead of `ProblemDetails` |
| Exceptions | an `IExceptionHandler` that branches on the path, registered before the problem details one |
| 401, 403 | the API key handler's `HandleChallengeAsync` / `HandleForbiddenAsync` write the body |
| 404, 405, bodiless | `UseStatusCodePages` with a path branch |
| 429 | rate limiter `OnRejected` |
| Malformed JSON | Wolverine writes `ProblemDetails` itself; an `IProblemDetailsWriter` may not intercept it. [verify] Fallback: read the body in the endpoint (`HttpContext.Request`) with own converter, or plain Minimal API for compat routes |

Spike the last row first; it decides whether compat routes are Wolverine.HTTP or Minimal API endpoints that call
`IMessageBus`.

## 5. ASP.NET

### 5.1 API key and OIDC side by side

- Default scheme = policy scheme whose `ForwardDefaultSelector` picks the API key handler when the request has
  `Authorization: Bearer fc-...` (or `X-Api-Key`), else the cookie. Challenge selector: page to OIDC, API to 401.
- `ApiKeyAuthenticationHandler : AuthenticationHandler<ApiKeyOptions>`: hash the presented key (SHA-256), look up
  by unique index, cache for a short time, emit claims (key id, scopes, rate limit).
- Policies name their schemes, so dashboard pages never accept a key and compat routes never accept a cookie.
- Antiforgery only for cookie-signed mutations; API key requests skip it.
- Outreach has no API key scheme to copy.

### 5.2 Rate limiting per key from a DB setting [knowledge]

- `AddRateLimiter(o => o.AddPolicy("api", ctx => RateLimitPartition.GetTokenBucketLimiter(
  $"{keyId}:{limit}", _ => options)))`.
- The partition factory is synchronous and runs once per partition key, so resolve the limit earlier (auth handler
  puts it in a claim) and **include it in the partition key**, or a changed setting never applies.
- `UseRateLimiter()` after `UseAuthentication()`. `OnRejected` writes the compat body and `Retry-After`
  (`lease.TryGetMetadata(MetadataName.RetryAfter, out var after)`).
- State is in memory per instance; fine for single node.

### 5.3 Behind Traefik

- Copy `OS/Infrastructure/Http/{ForwardedHeadersRegistration,TrustedProxyOptions}.cs`: clear `KnownProxies` and
  `KnownIPNetworks`, enable `XForwardedFor | XForwardedProto` **only if a trusted proxy or network is
  configured**, else `ForwardedHeaders.None` (with empty lists ASP.NET trusts every sender).
- Traefik's Docker network range goes into that setting; OIDC redirect URIs depend on the scheme being right.

### 5.4 Data Protection on .NET 11 [knowledge]

- Built-in repositories: file system, EF Core `DbContext`, Redis, Azure. None for Marten, so keep the own
  `IXmlRepository` of 1.7. Certificate protection stays optional-but-warned for a self-hosted tool, or required as
  in Outreach; decide in the plan.
- Losing keys means stored provider secrets cannot be decrypted: the keys live in Postgres so one backup covers both.

### 5.5 Scraper specific [knowledge]

- SSRF: block private, loopback and link-local targets after DNS resolution (`SocketsHttpHandler.ConnectCallback`),
  and again per redirect and inside the headless browser.

## 6. Typeshift and LLM access

- NuGet: `Typeshift` 1.0.0-beta.1, net11.0 only, `Microsoft.Extensions.AI >= 10.11.1`. Add with
  `dotnet add package Typeshift --prerelease`. Docs `TS/docs/guide/`.
- Agents: `partial class X : Agent`, constructor chain `WithInstructions`,
  `WithChatOptions().WithProvider("k").WithModel("m").WithResponseFormat(...)`. `WithResponseFormat` is declared in
  code and not configurable per settings (`guide/reference.md`); `RunAsync<T>` needs a C# type. Host copies offer
  `WithSettingsId/WithConversationId/WithProvider/WithModel/WithModelPolicy`, no per-run response format. Possible
  only through run middleware (`IRunMiddleware`, `run.Options`) or the raw `CreateChatClientAsync(ChatOptions)`
  path (`guide/running-agents.md`).
- **Recommendation: for extraction with a runtime JSON schema use `IChatClient` directly**:
  `new ChatOptions { ResponseFormat = ChatResponseFormat.ForJsonSchema(schemaElement, schemaName, description) }`.
  Validate the returned JSON yourself (a schema validator or at least parse plus required keys). Not every
  OpenAI-compatible server supports `json_schema`, and OpenAI strict mode restricts schemas: fall back to
  `ChatResponseFormat.Json` plus the schema in the prompt.
- Use Typeshift only where Crawlstone needs an agent loop with tools. If the plan has none, leave it out of milestone 1.
- Runtime provider from DB settings with Typeshift: your own record deriving `ChatProvider { required string Kind;
  string? Name; Uri? Endpoint; string? ApiKey; string? Model }`, an `IChatProviderConnector.ConnectAsync`
  registered with `AddTypeshift().WithProviderConnector<T>()`, then `host.WithProvider(document)` or an
  `IDefaultProviderResolver` (`.WithDefaultProviderResolver<T>()`). Clients are cached per equal record and
  disposed after 10 idle minutes (`TypeshiftOptions.ProviderClientIdleTime`), so a changed key makes a new client.
- OpenAI-compatible client (package `Microsoft.Extensions.AI.OpenAI` 10.11.1):
  `new OpenAIClient(new ApiKeyCredential(key), new OpenAIClientOptions { Endpoint = uri })
  .GetChatClient(model).AsIChatClient()`.
- Direct path: an own singleton `IChatClientFactory` that caches by a `(endpoint, key, model)` record read from
  settings; do not register one `IChatClient` at startup. Do not wrap Typeshift's client with
  `UseFunctionInvocation()`/`UseOpenTelemetry()` (not allowed there).
- Errors: provider failures arrive as `ClientResultException`; map status to the API error. `ModelPolicy` is
  experimental (TYPESHIFT001).
- Tests: a scripted `IChatClient` behind the factory. Copy
  `TS/samples/Typeshift.Samples.Docs/Hosting/ScriptedChatClient.cs` (reply queue, recorded calls, streaming via
  `ToChatResponseUpdates`) or the richer `TS/tests/Typeshift.Tests/Testing/Fakes/ScriptedChatClient.cs`
  (`Reply(steps)`, `Requests`, `Options`, fails on unscripted calls).

## 7. Skill rules that shape the plan

Source `/home/user/agent-skills/plugins/*/skills/`. Crawlstone's own AGENTS.md wins on conflict.

1. One test class per subject, one business rule per test, named `Given_<state>_<outcome>` or `<outcome>`; no
   `When_`.
2. Only `// Arrange`, `// Act`, `// Assert`, `// Act & Assert` comments in tests; one assertion per statement, no
   `.And/.Which/.Subject`; recurring checks become `.Assert` extension-block assertion classes.
3. `Given(` blocks: one event per line, `);` on its own line. No `Task.Delay`; gates are
   `TaskCompletionSource`; touched classes run three times.
4. Test folders mirror production slices, with `Support/` per slice and a shared `Testing/`; convention tests with
   an exemption ratchet from the first milestone.
5. One Postgres container (assembly fixture), database per fixture, a collection fixture per slice; a class fixture
   only for different configuration or long serial time.
6. `TestBase` offers `AggregateId` and `Given`; seed read models by appending events, never by storing projection
   documents.
7. Success through `InvokeAsync`, failures through send with `DoNotAssertOnExceptionsDetected` and `Fault<T>`;
   shared `Timeouts`, drain 2 s, `RunWolverineInSoloMode`; wait for projections only when events exist.
8. bUnit: services registered before the first render, portal host, one render per test, renderer info after
   registrations; pages with data render against the real Alba host and wait on the DOM (`WaitForStateAsync`).
9. Test data: `TestValue<T>` (Default/Updated/Invalid), one data class per slice reached as `Data`,
   `TestFaker.ForCurrentTest()`, one parameterless builder per command and event; no `new Faker(`.
10. Production code: public members read as named steps, braceless guards first, fetch-or-throw helpers, await then
    use, pipelines one call per line, 120 columns.
11. One type per file, namespace = folder; a feature registers itself in one `Add<Feature>()` (or module) with
    `Commands/Endpoints/Events/Projections/ValueObjects/Options` subfolders from three files up.
12. Methods up to 60 lines, classes up to 300; comments say why in one line; XML summaries one sentence.
13. Convention tests: `Program.cs` at most 15 lines, no static method that takes a service, at most four parameters
    besides `CancellationToken`.
14. Commits: `<Past-tense verb> <file or feature>, <what changed>` within 72 characters, staged by pathspec.

## 8. Test packages

- **Alba 9.0.1** over 8.x: targets net10/net11 with Mvc.Testing 11 (8.5.3 tops out at net10 with Mvc.Testing 10).
  `AuthenticationStub` replaces every scheme by default; pass the scheme name to the constructor to stub only one,
  which Crawlstone needs so API key tests run the real handler. Outreach noted limits on stubbing the default scheme
  alone. [verify] A query string inside `Post.ByteArray(...).ToUrl(url)` is lost: use `.QueryString(name, value)`.
  The `AlbaHost.For<Program>` + `UseSetting` pattern of `FixtureBase.cs` carries over.
- **xunit.v3 4.0.4**: compatible; MTP runner via `global.json`; filters on the executable are `-class`, `-method`.
- **bUnit 2.15.2**: supports net11; `BunitContext`, `AddAuthorization()` for auth state. `InputFile.UploadFiles`
  blocks until the handler ends: start it off the renderer thread when holding the upload.
- **Testcontainers 4.17.0** needs a Docker daemon in the build environment.
- **Playwright 1.65.1** + `Deque.AxeCore.Playwright` 4.14.0 for E2E; Crawlstone also uses Playwright at run time for
  rendering, so pin one version for both and install browsers in the image.

## 9. Open items to settle by spike (before detailed planning)

1. Compat error body for malformed JSON under Wolverine.HTTP (4.1).
2. Buffered `crawl-pages` queue while `UseDurableLocalQueues` is on (3.8).
3. `ByRollingRange` signature and behavior with a non-v7 timestamp member, and its DDL at run time (3.2).
4. `FakeTimeProvider` versus Wolverine 6 scheduled messages (3.7).
5. Alba 9 stubbing only the cookie scheme (8).
