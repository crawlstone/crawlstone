# Crawlstone project brief

The owner wrote this brief together with Claude before the build. It is the source of truth for scope. The owner (Maxi) is away until the project is finished. Don't ask him questions. Take the safe default, record it in `ledger/decisions.md` and keep going.

## 1. Goal

Crawlstone is a self-hosted replacement for Firecrawl, written in .NET. It turns web pages into LLM-ready content and searches the web. It is internal and single-tenant, run by weboost. Its first consumer is Outreach, which today calls Firecrawl through the `firecrawl-sdk` NuGet package. Outreach must be able to switch to Crawlstone by changing only the base URL and key.

## 2. Scope

v1, in priority order:

1. **Scrape.** One URL to markdown, cleaned html, raw html, links, metadata, screenshot and JSON. Options: only main content, include/exclude tags, wait for, timeout, mobile, custom headers, cache max age.
2. **Search.** Web search with optional scraping of each result.
3. **Crawl, Map, Batch scrape.** Whole-site crawl with depth, path filters and limits. URL discovery (sitemap + links). Async scraping of many URLs. Jobs with status polling and optional webhooks.
4. **Actions and screenshots.** Click, scroll, type, wait and press before scraping. Viewport and full-page screenshots.
5. **LLM JSON extract.** Schema or prompt to structured JSON.
6. **Document parsing.** Web-hosted PDF and DOCX to markdown.

Deferred, not in v1: change monitors, Agent/Interact/browser sandbox, multi-tenancy, credits and billing. If one of these turns out almost free once v1 stands, it may go in. Record that in `ledger/decisions.md`.

## 3. API

- **Native API.** Crawlstone's own clean, versioned design under `/api/v1`.
- **Firecrawl compatibility layer.** A thin facade that maps Firecrawl's v2 endpoints and shapes onto the native handlers. Check which API version the .NET `firecrawl-sdk` actually calls, and cover that version too if it differs.
- **Contract test.** An Alba test drives Crawlstone's compat endpoints with the real `firecrawl-sdk` package, at the version Outreach uses and at the latest version.
- **License.** Firecrawl is AGPL. Learn its behavior from its public docs and API reference. Never copy its code.

## 4. Auth

- **API callers:** API keys issued in the dashboard. Show a key once and store only a hash. Keys can be rotated and revoked, and show when they were last used. Rate limits apply per key.
- **Dashboard:** OIDC against our Authentik (auth.weboost.at). Access needs membership in an Authentik group whose name is configurable.

## 5. Engine

- **Escalation ladder.** Plain HTTP first, with realistic headers, HTTP/2 and decompression. Headless Chrome for JS-rendered pages, and when the HTTP result looks blocked, empty or like a challenge page. Then a proxy. Record which rung served each request.
- **Browser.** Playwright for .NET or raw CDP, the planner decides. The cloud dev VM has Chrome for Testing at `$CHROME_PATH`. The Docker image ships its own browser.
- **Proxies.** A provider-agnostic proxy pool configured in the dashboard, with per-domain stickiness, health tracking, rotation and fallback. Production will use static residential proxies from proxy-cheap.com. No credentials exist yet, so test the proxy path against a local proxy container.
- **Politeness.** Concurrency and delay limits per host. robots.txt is respected by default, with a global toggle in settings.
- **Out of scope:** solving CAPTCHAs.
- **Content.** Readability-style main-content extraction (e.g. SmartReader), then markdown via the `ReverseMarkdown` library as the baseline, extended with own converters where its output is weak (tables, code, relative links, images).
- **Documents.** PDF via PdfPig, DOCX via OpenXML.
- **Cache.** Firecrawl's `maxAge` semantics, stored in Postgres, with a bypass per request.

## 6. Search

A provider interface. Default: a self-hosted SearXNG container in docker compose, no key needed. Brave and Serper adapters become active only when a key is configured. No paid provider exists yet. Free and keyless alternatives are fine for testing, but the builders have to find them and check that they work.

## 7. LLM

- **Library.** Use Typeshift (weboost-at/Typeshift, on NuGet) and Microsoft.Extensions.AI for in-code AI tasks.
- **Provider.** Any OpenAI-compatible endpoint, with base URL, key and model in settings. A paid inference service will be chosen later.
- **Tests.** Use a fake `IChatClient`. The live LLM smoke is an owner call unless a free endpoint is found.

## 8. Configuration

- **Bootstrap settings** live in `appsettings.json`, overridable by environment variables and a `.env` (standard `__` mapping): connection string, Authentik, data protection, OTLP endpoint.
- **Everything tunable at runtime** is editable in the dashboard: engine, proxies, search providers, LLM, limits, robots. It is stored in Marten, overrides the appsettings defaults, and every change is audited. Secrets entered there are encrypted at rest with ASP.NET Data Protection (keys in Postgres).
- **Keep it lean.** One generic settings mechanism, not hand-built plumbing per setting.

## 9. Dashboard

Minimum pages: recent activity, API keys, a playground to try scrape and search, jobs with detail, request log, settings, audit log. All of them follow `docs/ui-rules.md` (appendix A). Build own Blazor components the way Maxi10022/outreach does. No third-party component library.

## 10. Architecture and stack

- **Architecture.** Vertical slice architecture. One web host `src/Crawlstone` with `Features/<Feature>/` folders. Tests in `src/Crawlstone.Tests`.
- **Platform.** .NET 11, C# 14, central package management.
- **Critter Stack.** Marten 9 for documents and events and Wolverine 6 with Wolverine.HTTP. Event-source where history matters: jobs, API keys, settings. Use durable Wolverine messaging for crawl and batch work.
- **Tests.** xUnit v3, Alba 8, Testcontainers (Postgres), FluentAssertions 7, bUnit for pages, Bogus for data.
- **Observability.** OpenTelemetry traces, metrics and logs over OTLP, plus health endpoints.
- **Delivery.** A Dockerfile and a docker compose file (crawlstone, postgres, searxng), ready for Dokploy behind Traefik. Agents never deploy.

## 11. How work is done

- **Skills.** Use Maxi10022/agent-skills: `dotnet-coding`, `dotnet-testing`, `git-workflow`, and for orchestration `agent-orchestration/long-horizon-delegation`. Use Outreach's house idioms where they fit (its `CLAUDE.md`).
- **Git.** Everything lands on `main` and is pushed to origin after each landed slice. This overrides the skill's "never push". No PRs, no remote feature branches, never force-push.
- **CI.** No GitHub Actions workflows.
- **References:**
  - Maxi10022/outreach: backbone, Critter Stack config, Authentik/OIDC security, own Blazor components, house idioms. It got messy lately. Copy the patterns that are consistent across it, not one-off code.
  - weboost-at/brand: brand tokens.
  - weboost-at/Typeshift: AI helper library.
- **Known owner calls:** proxy-cheap credentials, search API keys, inference endpoint and key, creating the Authentik application and provider, production deploy.

## 12. Repository layout for the build

| Path | Owner | Content |
|---|---|---|
| `docs/request.md` | bootstrap | this brief, verbatim |
| `docs/ui-rules.md` | bootstrap | appendix A with placeholders filled |
| `docs/bootstrap.md` | bootstrap | what exists, how to run, test, start services |
| `ledger/BOOTSTRAP` | bootstrap | `done <sha> <iso-time>` once the skeleton is green and pushed |
| `docs/plan/` | planner | CTO plan and lead-dev plans |
| `ledger/` (rest) | planner, then orchestrator | STATE, LOCK, RESUME.md, master-sequence.md, decisions.md, owner-calls.md, reports/, progress/ |
| `.claude/agents/` | planner | builder, reviewer, sweeper definitions |
| everything else | bootstrap, then builders by slice | code, config, compose |

## Appendix A: UI rules

Placeholders to fill when writing `docs/ui-rules.md`:

- **`<Old app / existing UI>`:** Firecrawl's own web dashboard.
- **`<stack>`:** Blazor (interactive server) + scoped CSS, own components as in Maxi10022/outreach.
- **Brand source:** weboost-at/brand. If it can't be read, use the tokens in Maxi10022/outreach. Fill the hex values, neutral scale and fonts from there.
- **Phone-width pages:** sign-in, API keys and job detail.

The owner's rules follow verbatim.

### UI rules

These rules apply to every page and component you build. A separate reviewer with fresh context checks each page against the QA checklist at the end. You never review UI you built yourself.

#### 1. Principles

- **Borrow, don't invent.** Before you build a pattern, name 2–3 well-regarded products that solve it. Report what you borrowed from each. Agents are bad judges of what looks good, so the references decide.
- **<Old app / existing UI> is never a reference.** Don't use its layout, flows, navigation or wording. Replacing how it works is the point of this project.
- **shadcn/ui is the baseline** for component anatomy, states, spacing, radius, focus rings and token names. Use its docs to decide how a component should look and behave. Build it in <stack, e.g. Blazor + CSS>.
- **Fit the task.** Forms are fine where they fit. Use other modern patterns where they fit better: graphs for pipelines, triage queues for review, canvases for visual config, inline editing for settings.
- **Less on screen.** Show only what the user needs to decide or act. Put details behind hover, expand or a side panel.

#### 2. Brand

Source: <brand repo / guide>.

| Token | Hex | Use |
|---|---|---|
| <ink> | <#…> | Text, primary actions, dark surfaces |
| <accent> | <#…> | Small accents only: state dots, focus accents. Never body text or large fills. |
| <paper> | <#…> | Light surfaces |
| <muted> | <#…> | Secondary text |

- Neutral scale: <matching shadcn base palette, e.g. slate>.
- Typeface: <font>, self-hosted woff2. Numbers in tables use tabular figures. Code uses <mono font>.
- Destructive actions use a neutral button plus a confirmation dialog that names the effect. Red goes only on the small icon or the confirm button's border. Never use a filled red button.
- Light and dark themes are built from the same semantic tokens.

#### 3. Tokens

There are two layers of CSS custom properties:
1. Brand tokens from the brand source.
2. Semantic tokens with shadcn names: `--background`, `--foreground`, `--card`, `--popover`, `--primary`, `--secondary`, `--muted`, `--accent`, `--destructive`, `--border`, `--input`, `--ring`, `--radius`, plus `--success`, `--warning`, `--info`.

Components use semantic tokens only. Spacing sits on a 4 px grid. Base UI text is 14 px, secondary text 13 px. Motion lasts 150–200 ms and respects `prefers-reduced-motion`. Icons are Lucide, inline SVG.

#### 4. Content rules

- No internal identifiers anywhere. That means no GUIDs, database ids, version numbers or raw enum names. Business identifiers people actually use are fine.
- No KPI tiles in the style "{number} {thing}" (e.g. "16 Delivered"). Put counts in sentences, tables, or charts with axes.
- Don't tack an explanation onto a sentence with a dash. Write a second short sentence.
- Don't invent decorative descriptions. Text states only facts the system knows.
- Keep it short and in sentence case. Buttons are verbs ("Rotate key", not "Rotation").
- Show times as relative ("2 h ago"), with the absolute time on hover.
- Empty state: one sentence and one action. Error: what happened and what to do.
- Don't add artificial whitespace padding or alignment in code.

#### 5. Reference products per pattern

Pick from this list, or add your own for patterns it doesn't cover:

| Pattern | Look at |
|---|---|
| Notifications inbox | GitHub notifications |
| Pipeline / run graph | GitHub Actions |
| Lists, tables, triage, shortcuts | Linear |
| Command palette | Linear, Raycast, Vercel |
| Settings pages | Vercel, Stripe Dashboard |
| API keys | Stripe, OpenAI |
| Setup wizard / onboarding | Stripe onboarding, Vercel new project |
| Chat, tool calls, agents | Claude.ai, Claude Code on the web |
| Visual editor | Webflow Designer, Figma |
| Node / routing canvas | n8n, React Flow examples |
| File browser | GitHub file tree, VS Code explorer |
| Version history | Google Docs, Figma |
| Audit log | GitHub, Vercel |
| Job / queue controls | Inngest, Trigger.dev |
| Charts | Vercel Analytics, Plausible |
| Keyboard review queue | Superhuman |
| Quick lookup | macOS Spotlight, Raycast |

#### 6. Layout and interaction

- Desktop first (1440 and 1024 px wide), still usable on tablet. These must also work at phone width: <list>.
- Table headers are sticky. Long lists are virtualized and use keyset paging.
- Side panels (sheets) show detail without losing the list. Deep work gets a full page.
- Use optimistic UI only where a rollback is clear. Everywhere else, show an inline pending state.
- Every destructive or costly action confirms with its exact effect.
- Every canvas UI has a list alternative that works with the keyboard.
- Every page has empty, loading (skeleton), error (with retry) and no-permission states.
- Command palette on Ctrl+K and a shortcut sheet on `?`.

#### 7. Accessibility

WCAG 2.2 AA: contrast, full keyboard use, visible focus, labels, ARIA on custom widgets, live regions for streaming text and toasts.

#### 8. Process

1. **Before building:** do reference research (§1, §5) and write down what you'll borrow.
2. **Build** using tokens only.
3. **QA:** a fresh reviewer runs the checklist below and attaches screenshots to the report. Nothing counts as done until it passes.

##### UX QA checklist (per page)

1. Screenshots at 1440 and 1024 px, light and dark. Phone width where §6 requires it.
2. States: empty, loading, populated, long content, many items, error, no permission.
3. Keyboard pass: every action reachable, focus order sane, shortcuts documented.
4. axe-core: no serious or critical violations.
5. Content rules (§4): no ids, no number tiles, no dash clauses, short copy.
6. References: which products were compared, what was borrowed, side-by-side notes. Citing <old UI> fails the check.
7. Tokens: no raw colors or spacing values outside the token files.

#### Report

For each page or work package, report:
- what you built
- which references you used and what you borrowed
- what you verified (commands and their results)
- the screenshot index
- any open questions

Never call unrun or unchecked UI done.
