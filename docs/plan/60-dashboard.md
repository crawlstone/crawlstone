# 60 Dashboard

Blazor interactive server without prerendering, own components, scoped CSS. `docs/ui-rules.md` is the law for every
page: its process (§8), content rules (§4) and QA checklist hold; this plan says what each page must do. Firecrawl's
dashboard is never a reference. Sources for porting: `research/stack.md` §2.

## 1. Process per UI slice

1. Reference research: open the public docs, screenshots or demos of the products named below, and write
   `docs/qa/<slice>/references.md`: product, what was borrowed, what was left out. Two or three products per pattern.
2. Build with tokens only. bUnit test per state.
3. Self-check in the running app with the demo data of §3 at 1440 and 1024 px, light and dark.
4. A fresh `crawlstone-ux-reviewer` runs the checklist. A blocked page goes back once with the findings; a second block
   goes to the orchestrator for a ruling.

## 2. Design system and shell (slice of its own)

> **The code differs:** all of this is built, and the placeholder pages have been replaced.

- **Exists from bootstrap** (`docs/bootstrap.md`, Components): tokens, fonts, Button, IconButton, Icon, Spinner,
  Skeleton, StatusDot, Logo, Input, FormField, Dialog, Sheet, Toast, Tooltip, DataTable, EmptyState, Sidebar, the
  shell with theme and sign-out, access documents, placeholders per page. This slice completes and hardens it.
- **Location:** `src/Crawlstone/Components/Ui/<Group>`, namespace equals folder, assets in
  `src/Crawlstone/wwwroot/{css,fonts,js}`. A feature's pages live in `Features/<Feature>/Pages/`.
- **Port from Outreach** (`/home/user/outreach/src/Outreach.Ui`, the owner's own code), in the order of
  `research/stack.md` §2.1. Still needed: Textarea, Select, Checkbox, Switch, RadioGroup, Popover, DropdownMenu,
  CommandPalette, Combobox, Tabs, Breadcrumbs, CodeBlock, RelativeTime, Kbd, Progress. Not ported: FileTree,
  SplitPane, Stepper, TaskList, DiffView, Avatar, Timeline.
- **Differences to handle:** a circuit instead of WebAssembly. No service holds an `IDocumentSession` across events; a
  page opens one per load. Pointer-move handlers become CSS or JS, since each event is a round trip. JS calls tolerate
  `JSDisconnectedException`.
- **Tokens:** Outreach's two layers unchanged: brand (`--wb-ink #0F172A`, `--wb-red #EF3340`, `--wb-paper #FFFFFF`,
  `--wb-slate #64748B`) and semantic. Slate is the neutral scale. Space Grotesk and JetBrains Mono, self-hosted.
- **Name and logo:** the product is called Crawlstone. The sidebar shows the weboost icon and the word "Crawlstone" in the UI
  face. The weboost wordmark is not altered.
- **Shell:** sidebar with Activity, Playground, Jobs, Request log; below a divider API keys, Proxies (new entry),
  Settings, Audit log. Top bar: breadcrumbs, command button, theme, account menu. At phone width the sidebar becomes a
  sheet. Ctrl+K opens the command palette (pages, "Issue API key", "New scrape"), `?` the shortcut sheet, `g` then a
  letter jumps.
- **Connection state:** own reconnect banner ("Connection lost. Reconnecting."), a reload button when the circuit is
  gone.
- **Error boundary** around the page body, so one failed page never takes the shell down.
- **Sign-in:** a page request without a session goes straight to Authentik, so there is no sign-in page of Crawlstone's
  own. The documents for no access (naming the group, with sign-out), a failed sign-in and errors exist from bootstrap
  and get their UX QA here, at phone width too, since `docs/ui-rules.md` §6 lists sign-in.
- **Gallery** `/dev/ui`, Development only: every component with its states, so the UX review of the system has a page.

References: shadcn/ui for components, Linear and Vercel for the shell.

## 3. Shared page rules

> **The code differs:** the demo data stands in `Features/*/Demo` and is written with `--seed-demo=true`; there is no
> `tools/demo-data`.

- **Live data.** `ILiveFeed`: an in-process publisher with topics (`requests`, `jobs`, `job:{id}`, `settings`). Pages
  subscribe in `OnInitializedAsync`, coalesce to at most one render per 500 ms, unsubscribe in `DisposeAsync`. New
  rows do not move what the reader looks at: a "Show 12 new requests" button appears when the list is scrolled.
- **Lists.** `DataTable` with sticky header, keyset paging, virtualized rows. Filters live in the query string, so a
  view can be linked. Row opens a sheet; `Enter` and arrow keys work.
- **States.** Skeleton while loading, empty with one sentence and one action, error with retry, no permission.
- **Words.** `EnumLabels` gives every status, rung and error code its human text: "Fetched directly", "Rendered in
  browser", "Direct through proxy", "Browser through proxy". No code, enum name or id on screen. Copying an id for
  support sits in the overflow menu.
- **Demo data.** `tools/demo-data`: a Development-only seeder (`--seed-demo`) that writes keys, 2,000 request records
  over 7 days, jobs in every state, proxies, settings changes. It uses the real commands where history is shown.

## 4. Pages

### 4.1 Activity, `/` 

Answers "is it healthy, and what is it doing?" One sentence sums up the last 24 hours ("4,210 requests, 3 % failed,
median 1.2 s."). Below: a chart of requests per hour, stacked by outcome, with axes and a table alternative; running
jobs with progress; the failures of the last 24 hours grouped by reason and host with a link to the filtered request
log; a notice when a provider or all proxies are down. No number tiles. References: Vercel Analytics, Plausible.

Backend: `ActivityQueries.GetSummaryAsync(window)` over `RequestRecord` grouped by hour and outcome (SQL), cached 15 s.

### 4.2 Playground, `/playground`

Tabs Scrape and Search. Left: URL and the common options (formats, main content only, wait, mobile, fresh), the rest
under "More options", actions as an ordered list that can be edited and reordered by keyboard. Right: result with tabs
per format (Markdown rendered and source, HTML, Links, Images, Screenshot, JSON), a line that tells how it was
fetched, the attempts, warnings. "Copy as cURL" and "Copy as C#" show the same request with a placeholder for the key.
The run uses the signed-in user as caller, streams the current rung as status text and can be cancelled. State lives
in the query string except headers. References: Stripe API explorer, Hoppscotch, Postman.

Rendered markdown is made from sanitized HTML (Markdig without raw HTML, links with `rel=noopener`), never the page's
own HTML. The HTML tab is text.

### 4.3 Jobs, `/jobs` and `/jobs/{id}`

List: host or first URL, kind, status, progress, started, by which key; filters status, kind, key. Detail (works at
phone width): what was asked for in words, progress bar with counts in a sentence, pages table (URL, status, how
fetched, duration, error) with a state filter, page content in a sheet, webhook deliveries, "Cancel job" with a dialog
that names what stops and what stays. A finished job offers "Run again". Expired content says so. References:
Trigger.dev, Inngest, GitHub Actions.

### 4.4 Requests, `/request-log`

One row per API call, playground run and job page: time, URL or query, type, result, how fetched, cache, duration,
caller. Filters: type, outcome, host, key, time range; text search on URL prefix or host. The sheet shows the attempts
as a small timeline with reasons, options, warnings, and "Open in playground". References: Vercel logs, Stripe API
logs.

### 4.5 API keys, `/api-keys`

Table (cards at phone width): name, last four characters, created, last used, limit, state. Actions: issue (dialog
with name and limit, then the key once with copy and "I have stored it"), rename, change limit, rotate (names the
grace period and when the old key stops), revoke (type nothing, but name the effect and the last use). Below the list:
how to call Crawlstone with `firecrawl-sdk` and with cURL. References: Stripe, OpenAI.

### 4.6 Proxies, `/proxies`

Table: name, address, country, state, health over the last day, last used. Add and edit in a sheet (scheme http,
https, socks5, host, port, user, password, country, note), "Test" fetches an echo URL through it and shows the
outcome, enable, disable, remove. Paste several lines of `host:port:user:password` to import; a preview comes before
the import. Empty: one sentence and "Add proxy". References: Vercel domains, Bright Data's zone list for vocabulary
only.

### 4.7 Settings, `/settings/{section}`

Sections come from the settings metadata (`80-ops.md` §3), left navigation on wide screens. Each row: label, one-line
help, control by type (switch, number with unit, select, text, secret, list), the default, and "Reset" when
overridden. Rows save one by one with inline pending and error states. A secret shows "Set" or "Not set" and
"Replace". Search field over all sections. "Test" buttons for SearXNG, Brave, Serper and the LLM. References: Vercel,
Stripe Dashboard.

### 4.8 Audit log, `/audit-log`

Sentences with actor and time ("Anna rotated the key Outreach"), grouped by day, filters actor, area and time, old and
new value in the row's expansion; secrets say only that they changed. References: GitHub, Vercel.

## 5. Edge cases

- A URL of 2,000 characters, a title in Arabic, markdown of 2 MB (the viewer shows the first 200 KB and offers the
  download), 10,000 job pages, a job that ends while its cancel dialog is open.
- A key revoked in another tab, a setting changed by someone else while a row is being edited (the row says so and
  keeps the input).
- The circuit drops during issue: the key was created and never seen. The list marks a key never copied as "Never
  used" and rotating it is one click.
- Clock and time zone: times show in the browser's zone, read once per circuit through JS.

## 6. Tests

bUnit per page and state on the real Alba host where data matters (skill `blazor-bunit-page-tests`); component tests
for each ported component with behaviour (dialog focus, combobox keys, table paging); a convention test that no
`.razor.css` outside `tokens.css` holds a raw color; one that no page renders a Guid from the demo data.

## 7. Acceptance checks

1. Every page passes the UX QA with screenshots in `docs/qa/<slice>/`.
2. A stranger can issue a key, scrape a page and find that request in the log without help.
3. Two browsers side by side: a job started in one shows its progress in the other within a second.
