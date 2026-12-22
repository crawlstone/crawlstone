# 80 Operations

Container, compose, settings, telemetry, retention, release. Agents build and run all of this locally and never deploy.

## 1. Dockerfile

Exists from bootstrap: multi-stage, .NET 11, Chrome for Testing pinned by version and checksum at `CHROME_PATH`, no
root, health check. Still to do:

- Playwright's driver: publish with `-r linux-x64`, so only that Node is in the image, add `libatomic1`, and `chmod
  a+x .playwright/node/linux-x64/node` in the build stage. It is published with mode 744, so the non-root user cannot
  start it otherwise (verified).
- `fonts-noto-cjk`, so screenshots of Asian pages are readable.
- Chrome's own sandbox needs user namespaces, which container defaults may refuse. Decision: `Browser:Sandbox = auto`:
  probe once at start, fall back to `--no-sandbox` with a warning in the log. `docs/operations.md` documents the
  seccomp profile that keeps the sandbox on.
- Target: image under 1.6 GB, cold start under 15 s with an existing schema.

## 2. Compose

Exists from bootstrap: `docker-compose.yml` with `flint`, `postgres` (18) and `searxng` (pinned), ports on loopback
only, health checks, `.env.example`, `scripts/dev-services.sh`. Dokploy adds its network and domain. The ops slice
adds a memory limit for `flint` (4 GB, tunable) and verifies the whole stack from a clean checkout. A cloud VM's build
needs its own certificate and mirror: `docs/bootstrap.md`, Open points.

## 3. Settings

### 3.1 Mechanism (P9)

> **The code differs:** the overlay is `Infrastructure/Settings/SettingsOverlay` behind `IOptionsMonitor<T>`, not a
> configuration source (D16).

```csharp
[RuntimeSettings("Fetching", Order = 10)]
public sealed class FetchingOptions
{
    [Setting("Respect robots.txt", "Skips pages a site asks crawlers to leave alone.")]
    public bool RespectRobots { get; set; } = true;

    [Setting("Delay per host", "Time between two requests to the same host.", Unit = "ms"), Range(0, 60_000)]
    public int HostDelayMs { get; set; } = 250;
}
```

- `AddRuntimeSettings()` finds the marked classes, binds each to `Flint:<Section>` with data annotation validation,
  and adds `StoredSettingsProvider` as the last configuration source. `SettingsCatalog` holds the metadata for the
  page and the tests.
- **Load:** a hosted service reads `SettingOverrides` before the server starts to listen. The host does not start
  without the database.
- **Change:** `ChangeSetting(Path, Value, ExpectedVersion)` checks path and type against the catalog, validates the
  whole options object with the new value, appends `SettingChanged(Path, OldValue, NewValue, IsSecret)` and after the
  commit reloads the provider, which triggers `IOptionsMonitor` changes. `ResetSetting(Path)` removes the override.
- **Secrets** are strings marked `[Setting(..., Secret = true)]`: protected with purpose `Flint.Settings`, unprotected
  only inside the provider. A value that cannot be unprotected (lost keys) is treated as not set, logged once and
  shown as "Must be entered again".
- **Lists** are string arrays, stored whole as one value.
- **Restart-only** runtime settings do not exist. A consumer that caches (browser pool size) reacts to the change event.

### 3.2 Bootstrap settings

| Key | Default |
|---|---|
| `ConnectionStrings:Flint` | required |
| `Flint:PublicUrl` | empty: taken from the request |
| `Flint:Authentik:Authority`, `ClientId`, `ClientSecret` | required outside Development |
| `Flint:Authentik:RequiredGroup`, `Scope` | `flint-admins`, `openid profile email` |
| `Flint:DataProtection:Certificate:Pkcs12`, `:Password` | required outside Development |
| `Flint:ForwardedHeaders:KnownNetworks`, `KnownProxies` | empty: forwarded headers are ignored |
| `Flint:Shutdown:GracePeriod` | 30 s |
| `Flint:Egress:SystemProxy` | empty; else `HTTPS_PROXY` of the environment when set. For hosts whose only way out is a forward proxy. |
| `OTEL_EXPORTER_OTLP_ENDPOINT`, `OTEL_SERVICE_NAME` | empty (off), `flint` |

A new bootstrap setting also gets its line in `.env.example`.

### 3.3 Runtime settings

> **The code differs:** settings were added since; `.env.example` and the page Settings have them all.

| Section | Settings (default) |
|---|---|
| Fetching | `RespectRobots` (true), `RobotsAgent` ("FlintBot"), `UserAgent` (empty: that of the shipped Chrome), `AcceptLanguage` ("en-US,en;q=0.9"), `HostConcurrency` (4), `HostDelayMs` (250), `ConnectTimeoutSeconds` (10), `MaxBodyMegabytes` (50), `AllowedPrivateHosts` ([]), `RememberRungHours` (24) |
| Browser | `Enabled` (true), `MaxPages` (4), `RecycleAfterPages` (100), `SettleMs` (500), `MaxSettleMs` (5,000), `BlockMedia` (true), `BlockAds` (true) |
| Proxies | `Use` (blocked, always, never = blocked), `StickyMinutes` (30), `FailuresToRest` (3), `RestMinutes` (10), `TestUrl` |
| Content | `MaxDocumentPages` (500), `MaxMarkdownMegabytes` (10) |
| Cache | `Enabled` (true), `DefaultMaxAgeHours` (48), `MaxAgeDays` (7), `RetentionDays` (7) |
| Search | `Order`, `ScrapeConcurrency` (5), `CooldownSeconds` (300), `SearXng:BaseUrl` (`http://searxng:8080`), `Brave:ApiKey`*, `Serper:ApiKey`* |
| Llm | `BaseUrl`, `ApiKey`*, `Model`, `MaxInputTokens` (60,000), `MaxOutputTokens` (8,000), `TimeoutSeconds` (90), `Temperature` (0), `StructuredOutput` (auto, schema, json = auto) |
| Jobs | `Workers` (8), `DefaultConcurrency` (5), `MaxConcurrency` (20), `RetentionHours` (24), `MaxPagesPerCrawl` (10,000) |
| Webhooks | `SigningSecret`*, `AllowHttp` (true) |
| Limits | `RequestsPerMinute` (300), `StatusRequestsPerMinute` (1,500), `ConcurrentScrapes` (16), `QueuedScrapes` (200) |
| Retention | `RequestLogDays` (30), `FileHours` (24), `AuditDays` (0 = forever) |

\* secret.

## 4. Retention and blobs

- `IBlobStore`: `SaveAsync(session, content, contentType, expiresAt)` joins the session's transaction,
  `OpenAsync(token)`, `DeleteAsync`. Table `flint_blobs(id uuid, token text unique, content bytea, content_type,
  encoding, size, created_at, expires_at)`, index on `expires_at`. Token: 32 random bytes, base64url.
- `/files/{token}`: right content type, `nosniff`, `Content-Disposition` inline for images and attachment for the rest,
  `Cache-Control: private`, 404 when expired.
- `RetentionSweep`: hosted service, hourly and once at start, deletes expired rows in batches of 1,000 (`delete …
  where id in (select … limit)`): blobs, cache, robots, sitemaps, request records, job content, fingerprints, webhook
  deliveries. Logs one line per table with rows removed.
- The request log starts as a normal table with an index on time. Partitioning waits until the measured volume needs it.

## 5. Telemetry

- Spans: `scrape` (host, rung, outcome, cache), `fetch.http`, `fetch.browser`, `extract.content`, `extract.llm`
  (model, tokens), `search` (provider), `job.page`. Never a full URL: host and path without the query.
- Metrics: `flint.scrapes` (outcome, rung, cache), `flint.scrape.duration`, `flint.ladder.escalations` (from, reason),
  `flint.browser.pages` (in use), `flint.browser.restarts`, `flint.gateway.refused` (reason), `flint.search.requests`
  (provider, outcome), `flint.jobs.active`, `flint.jobs.pages` (state), `flint.proxies.healthy`, `flint.llm.tokens`
  (direction). Tags have few values: never a host or a URL.
- Sources of Marten, Wolverine, Npgsql, ASP.NET Core and HttpClient join. Logs go over OTLP and as JSON to the console
  in Production.
- Health: `/health/live` always answers; `/health/ready` checks Postgres and that settings are loaded. Browser,
  SearXNG and proxies are not part of readiness: they show on the Activity page and as degraded details.
- `deploy/grafana/` is not part of v1.

## 6. Shutdown

On SIGTERM: stop taking job pages, answer 503 on new scrapes, let running requests finish within the grace period (30
s), close Chrome, flush the request log and telemetry. Compose allows 45 s.

## 7. Tests and acceptance checks

- Settings: precedence of the three layers, change applies without restart, invalid value refused, secret never in
  events, lost key, concurrent change.
- Sweep on `FakeTimeProvider`. Files route per `70-testing.md` §6.
- `docker compose up --build` from a clean checkout: healthy within 90 s, one scrape of a JS page and one search. The
  ops slice runs this and puts the output in its report.
- Killing Chrome inside the container: the next browser scrape works.

## 8. Release checklist (kept in `ledger/release-checklist.md`)

Each slice reports new settings, routes, tables and packages; the orchestrator adds them. The handover slice turns the
list into the order an operator follows: Authentik application, secrets, first start, first key, SearXNG check,
proxies, LLM, Outreach.
