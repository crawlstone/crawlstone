# Architecture

One process does everything: the API, the dashboard, the job workers and a Chrome. Postgres keeps all state, SearXNG
answers searches.

```
API caller ──► /api/v1 ──────────┐
API caller ──► /v2 (Firecrawl) ──┼─► Scrape ──► Fetch ────► plain HTTP, Chrome, or either through a proxy
Dashboard ───► Blazor pages ─────┤       └─────► Content, Extraction ─► markdown, links, JSON, summary
                                 ├─► Search ──► SearXNG, Brave or Serper ─► Scrape
                                 └─► Jobs ────► durable queue ─► Scrape
```

`Crawlstone.Engine` is the backend as a library. `Crawlstone` hosts it together with the dashboard, in one process and
without HTTP between them. `Crawlstone.Dashboard` has the pages another host of the Engine shows too. Slices depend in one
direction, listed in `FeatureLayers.cs` and held by a test.

## How a page is fetched

1. **Checks.** robots.txt, the site's concurrency limit, and `AddressGuard`, which refuses private addresses.
2. **Plain HTTP** with the headers of a real Chrome.
3. **Chrome**, when the answer looks blocked, empty or unfinished, or the request needs a browser (screenshot, action,
   wait).
4. **A proxy**, when the site still refuses and a healthy proxy exists.

`LadderPlanner` picks the next step and `PageJudge` judges each answer. If every step fails, the caller gets the best
page there was, with its real status. A `HostProfile` remembers for a day which step a site needed.

Chrome has no network of its own. It reaches the internet only through `EgressGateway`, a proxy inside Crawlstone that
applies `AddressGuard` to every connection a page makes.

## How a page is read

`HtmlContent` parses the page, removes boilerplate, picks the main content and writes markdown. When in doubt it keeps
more: a menu too many is visible, a lost paragraph isn't. PDF and Office files are read in a separate process, because a
small hostile file can crash the parser.

## How a job runs

A crawl or batch is a set of `JobPage` rows. Each durable message carries one page, and every change happens under the
job's lock. The rows are the truth, so a message that arrives twice does no harm. After a restart a job goes on where
it was. Webhook events are rows too, delivered per job so that one dead receiver delays nobody else.

## Settings

Defaults in code < `appsettings.json` < environment < dashboard. Everything is a plain options class. The dashboard
edits what is registered with `AddEditableSection<T>`:

```
Dashboard ─► validate the whole section ─► Postgres ─► notify ─► StoredConfigurationProvider ─► IOptionsMonitor<T>
```

Changes are events, hold at once and appear in the audit log. Secrets are encrypted with a key ring in Postgres, which
a key from the environment protects. Stored values load as the host starts, since decrypting them takes its services.

## Decisions

| Decision | Because |
|---|---|
| Apache-2.0 | Everybody may use it, and there is nothing to protect that a stricter license would. |
| One instance; limits and the browser pool live in the process | Shared limits cost something on every fetch, for a load one host carries. During a deployment two may overlap: jobs are locked in Postgres, and only the limits count twice for that moment. |
| The language model is chosen for each caller, through `IModelSettings` | A host with several users can let each bring their own. The Engine's own choice is the server's model for everyone. |
| Scrape, search and map are services, not messages | The caller waits for them, so a durable queue adds nothing. |
| `/v2` uses minimal API with its own JSON reader | Every error, even malformed JSON, needs Firecrawl's shape. |
| Only `/v2`, and 410 for `/v1` | Firecrawl has shut `/v1` down as well. |
| A site's error page is a success with its status | Firecrawl's clients expect that. |
| Files and results live in a Postgres table | No second store to run and back up. |
| A caller's actions run once, never again | A form may have been sent. |
| robots.txt counts for single pages too | The brief asked for it. The configuration has a switch. |
| No disguise beyond realistic headers, no CAPTCHA solving | Crawlstone reports a block and doesn't fight it. |
| JSON extraction uses `IChatClient`, not Typeshift | Callers bring their schema at run time; Typeshift fixes it in code. |
| Alba 8, Marten 9, Wolverine 6 | The brief names these majors. Docs online may describe newer ones. |
| Settings have short names in the environment, `OIDC_CLIENT_ID` for `Oidc:ClientId` | A rule turns one into the other, so no list of names has to be kept. |
| The dashboard edits every setting that takes effect while Crawlstone runs | Tuning a running server needs no restart. The type of the property makes the field, so one more setting costs a label and a sentence. |
| Telemetry is set in the environment alone | OpenTelemetry reads its settings once, at the start. |
| Lists stay in the configuration | Those of hosts and addresses guard the private network. The configuration also merges lists by index, so a shorter stored one would keep the end of the configured one. |
| The webhook secret is an editable section of its own | A rotation goes with the revision its section had, and no other setting may change that. |
| The image ships ungoogled-chromium | Google's terms forbid to pass Chrome for Testing on. Chromium's own builds lack the security fixes of the stable versions. |
| Fallout runs the tests and the release, and generates the workflows | The logic is C#, and every step but the publishing also runs on a developer's machine. |
| Blazilla runs FluentValidation in `Form` | The Engine and the dashboard share their rules. |
| No prerendering in the dashboard | A page needs its circuit anyway. |
| One local admin, everybody else through OpenID Connect | Crawlstone runs without a provider, and needs no user management. |
| No plain OAuth2 | It has no standard for who signed in or their groups. |
| The first visitor creates the admin, but never once an account or a provider exists | A deployment that lost its settings must not be up for grabs. |
| The key ring is encrypted with one random text | One command makes it, and it never expires. |
| Proxies with a private address are believed unless one is named | A proxy in Docker or on the same server just works. A container beside Crawlstone could fake a visitor's address, which only gets it around the limit on sign-in tries. |
| Two-factor sign-in is for the local admin alone | A provider asks for its own. |
| Accounts are plain documents in the dashboard, not ASP.NET Identity | One admin and one code need no user store. The Engine knows no users. |
| A session lasts 12 hours and groups are read at sign-in | Someone removed from the group keeps access until then. A sign-out, a new password or a new second factor ends all sessions of the account at once. |
