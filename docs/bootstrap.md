# Bootstrap

What the skeleton holds, how to run it, and what was decided on the way. No feature is built yet.

## What exists

| Part | Where | State |
|---|---|---|
| Host | `src/Flint/Program.cs`, `Infrastructure/` | ASP.NET Core on .NET 11 with Marten 9, Wolverine 6 and Wolverine.HTTP, durable local queues and the outbox |
| Sample slice | `Features/Status/` | `GET /api/v1/status`, anonymous: `{"status":"ok","version":"…"}` |
| Health | `Infrastructure/Health/` | `/health/live` (the process) and `/health/ready` (the database), anonymous |
| Telemetry | `Infrastructure/Telemetry/` | traces, metrics and logs over OTLP once `OTEL_EXPORTER_OTLP_ENDPOINT` is set |
| Sign-in | `Infrastructure/Authentication/`, `Authorization/` | cookie and OpenID Connect against Authentik, a required group, a fake admin in Development |
| Data Protection | `Infrastructure/DataProtection/` | keys in Postgres, encrypted with a certificate outside Development |
| Dashboard shell | `Components/Shell/` | layout, sidebar, phone navigation, theme button, sign-out, a placeholder for each page of the brief's §9 |
| Pages without a session | `Components/Documents/` | no access, sign-in failed, error |
| Design tokens | `wwwroot/css/tokens.css` | brand and semantic layers, light and dark |
| Base components | `Components/Ui/` | see [Components](#components) |
| Tests | `src/Flint.Tests/` | Alba on a Postgres container, bUnit, conventions for code, tests and styles |
| Containers | `Dockerfile`, `docker-compose.yml`, `deploy/searxng/` | Flint with Chrome, Postgres 18, SearXNG with its JSON API |

## Commands

```bash
scripts/dev-services.sh                      # Docker daemon if needed, then Postgres and SearXNG
scripts/dev-services.sh down                 # stop them, keep the database
dotnet run --project src/Flint               # the app in Development
dotnet build -v q -clp:ErrorsOnly
dotnet test --solution Flint.slnx            # starts its own Postgres container, not the one above
dotnet format Flint.slnx --verify-no-changes
python3 scripts/generate_icons.py --help     # after a change of Components/Ui/Foundations/icons.txt
docker compose up -d --build                 # all three containers, needs a .env (see .env.example)
```

A search by hand: `curl 'http://127.0.0.1:8888/search?q=postgres&format=json'`.

## Ports

All of them bind to the loopback interface.

| Port | What |
|---|---|
| 5080 | Flint from `dotnet run` |
| 8080 | Flint from docker compose (`FLINT_PORT`) |
| 5432 | Postgres (`POSTGRES_PORT`), database, user and development password `flint` |
| 8888 | SearXNG (`SEARXNG_PORT`) |

Inside the compose network the addresses are `postgres:5432` and `http://searxng:8080`.

## Settings

Defaults stand in `src/Flint/appsettings.json`; `.env.example` lists every variable. docker compose reads `.env`,
`dotnet run` reads environment variables only.

**Outside Development Flint starts only with** a connection string, the Authentik authority, client id and secret, and
a Data Protection certificate. Behind Traefik it also needs `Flint__ForwardedHeaders__KnownNetworks__0`, or it sees
plain http and no sign-in works.

A certificate for Data Protection, valid for ten years:

```bash
openssl req -x509 -newkey rsa:3072 -noenc -days 3650 -subj "/CN=flint-data-protection" -keyout key.pem -out cert.pem
openssl pkcs12 -export -inkey key.pem -in cert.pem -out flint.p12 -passout pass:<password>
base64 -w0 flint.p12    # the value of Flint__DataProtection__Certificate__Pkcs12
```

Whoever loses it loses every session and, later, the secrets the dashboard encrypts. Keep a copy.

## Components

Ported from Maxi10022/outreach (commit c3ebb15) with their tests: Button, IconButton, Icon, Spinner, Skeleton,
StatusDot, Logo, Input, FormField, Dialog, Sheet, Toast, Tooltip, DataTable (sticky head, virtualized rows, keyset
paging, sorting), EmptyState, Sidebar.

Left to the builders, each with a source to port in Outreach's `src/Outreach.Ui/`:

| Group | Components |
|---|---|
| Forms | Select, Checkbox, Switch, RadioGroup, Textarea |
| Overlays | Popover, DropdownMenu, Combobox, CommandPalette |
| Navigation | Tabs, Breadcrumbs, Stepper, TaskList, SplitPane |
| Data display | CodeBlock (with `clipboard.js`), RelativeTime, Timeline, DiffView, FileTree |
| Foundations | Avatar, Kbd, Progress |

The command palette on Ctrl+K and the shortcut sheet on `?` (`docs/ui-rules.md` §6) are open too; Outreach's
`keyboard.js` belongs to them. A port drops Outreach's `.resx` strings for literals, as the ported ones did.

## Decisions

**Stack**

1. **Alba 8, Marten 9, Wolverine 6** at their newest patch, since the brief names these majors. Newer ones exist
   (Alba 9, Marten 10, Wolverine 7).
2. **`Microsoft.Bcl.Cryptography` is referenced directly.** The version OpenIdConnect brings along has a known
   vulnerability (GHSA-jhxf-6qff-p2jg), which fails the build.
3. **One project.** The design system is the folder `Components/Ui`, not a project of its own as in Outreach.
4. **Schema changes are applied on startup** in every environment. Flint is one instance on its own database.
5. **`postgres:18`** instead of Outreach's pgvector image, since Flint stores no vectors.

**Access**

6. **Closed by default.** Every endpoint needs the required group unless it is opened by name. Open are the status,
   health, sign-in and sign-out routes, the documents and the static files.
7. **The required group defaults to `flint-admins`** (`Flint:Authentik:RequiredGroup`).
8. **A session lasts 12 hours and doesn't slide.** The groups are read at sign-in alone, so someone removed from the
   group keeps access until then.
9. **The fake admin** signs in only in Development, with `Flint:DevelopmentSignIn` on and no Authentik setting filled
   in. With the switch on anywhere else, Flint refuses to start. `appsettings.Development.json` switches it on.
10. **An API request without a session answers 401** as problem+json, a page request goes to Authentik.
11. **A missing certificate stops the start** outside Development, because the key ring would lie unencrypted in
    Postgres. Outreach does the same.

**Dashboard**

12. **Navigation:** Activity (`/`), Playground, Jobs, Request log, API keys, Settings, Audit log. One placeholder
    serves them all until a feature brings its page.
13. **The theme** follows the system until someone picks one, which a cookie keeps, so the first paint is right.

**Containers**

14. **Chrome for Testing is pinned** by version and checksum in the `Dockerfile`, the version of the cloud VM. It has
    no arm64 build, so the image is linux/amd64 only. It carries Liberation and emoji fonts; pages in Chinese, Japanese
    or Korean need `fonts-noto-cjk` for screenshots.
15. **Flint runs as a user without root.** Chrome started there with `--no-sandbox`; whether to run it with its
    sandbox, which needs a seccomp profile, is a decision for the browser slice.
16. **SearXNG is pinned** to a dated tag. Its limiter is off, since only Flint calls it.

**Agents**

17. **`.claude/settings.json` registers the marketplace** as the task asks, but a headless session ignores it: the
    debug log of `claude -p` says "marketplace not registered" for all four plugins. `CLAUDE.md` therefore names the
    skills' paths in a checkout of Maxi10022/agent-skills too. The SessionStart hook does run there.
18. **A session rooted outside this folder** doesn't run the SessionStart hook. Run `scripts/dev-services.sh` there.

**Left out on purpose**

19. Outreach's redaction of exception texts and query strings in telemetry, its server-side session store, its
    permission catalog, breadcrumbs and user menu. Redact query strings before a feature takes secrets in one.

## Open points

- **The sign-in against a real Authentik is untested.** Tests cover the redirect, the group check and the sign-out's
  token with a stand-in configuration. The application and provider are an owner call.
- **A circuit that is open when its session ends** stays open until the page is reloaded.
- **No axe run and no UX review** of the shell yet. It was looked at in a browser at 1440, 1024 and 390 px.
- **The committed `Dockerfile` was built with two additions** that the cloud VM's network needs, its certificate and
  an Ubuntu mirror. The resulting image started in Production mode, and its Chrome took a screenshot.
