# For builders: running Crawlstone on your machine

The commands, the ports and the decisions that hold for the whole code. What Crawlstone can do stands in
[plan/HANDOVER.md](plan/HANDOVER.md), how it runs on a server in [operations.md](operations.md), how code is written
in the root `CLAUDE.md`.

## Commands

```bash
scripts/dev-services.sh                     # Docker daemon if needed, then Postgres and SearXNG
scripts/dev-services.sh down                # stop them, keep the database
dotnet run --project src/Crawlstone         # the app in Development
dotnet run --project src/Crawlstone -- --seed-demo=true --urls http://localhost:5080    # the same, with demo data
dotnet build -v q -clp:ErrorsOnly
dotnet test --solution Crawlstone.slnx      # starts its own Postgres container, not the one above
dotnet format Crawlstone.slnx --verify-no-changes
python3 scripts/generate_icons.py --help    # after a change of Crawlstone.Ui/Foundations/Icons/icons.txt
docker compose up -d --build                # all three containers, needs a .env (see .env.example)
```

A search by hand: `curl 'http://127.0.0.1:8888/search?q=postgres&format=json'`.

Tests that ask real sites are off; `CRAWLSTONE_LIVE=1` switches them on.

There are three test projects, none referencing another: `Crawlstone.Engine.Tests` (the Engine alone),
`Crawlstone.Ui.Tests` (the design system) and `Crawlstone.Tests` (the dashboard and the product as a whole).
`Crawlstone.Engine.Tests.SdkFloor` is the contract tests built again against the first release of the SDK; its
executable has the Engine tests' name. One class:
`src/<Project>/bin/Debug/net11.0/<Project> -class '<Project>.Features.Status.*'`.

## Chrome

`CHROME_PATH` names the Chrome for the app and the tests: Chrome for Testing in the version of the `Dockerfile`. In
Claude Code's cloud VM that is `/opt/pw-browsers/chromium`. Without it the app fetches over HTTP alone and the browser
tests fail.

## Ports

All of them bind to the loopback interface.

| Port | What |
|---|---|
| 5080 | Crawlstone from `dotnet run` |
| 8080 | Crawlstone from docker compose (`CRAWLSTONE_PORT`) |
| 5432 | Postgres (`POSTGRES_PORT`), database, user and development password `crawlstone` |
| 8888 | SearXNG (`SEARXNG_PORT`) |

Inside the compose network the addresses are `postgres:5432` and `http://searxng:8080`. The second is the default of
`Crawlstone__Search__SearXng__BaseUrl`, so under `dotnet run` set it to `http://127.0.0.1:8888`.

## Settings

Defaults stand in `src/Crawlstone/appsettings.json` and in the options classes of the two projects; `.env.example` lists every variable.
docker compose reads `.env`, `dotnet run` reads environment variables only.

Outside Development Crawlstone starts only with a connection string, the Authentik authority, client id and secret, and
a **certificate for Data Protection**. The commands that make one stand in
[operations.md](operations.md#before-you-start).

## Demo data

Each feature writes its own (`Features/*/Demo`), in Development only and only when asked with `--seed-demo=true`.
Another switch has to follow it: as the last one Crawlstone ends at once with code 1. What is there already is not added
twice. `tools/qa/serve.sh <port> <database>` runs a second Crawlstone on a database of its own.

## Components

`src/Crawlstone.Ui/` has every component the pages use, ported from Maxi10022/outreach with their tests;
`/dev/ui` shows them in Development. Not ported, since no page needs them: Stepper, TaskList, SplitPane, Timeline,
DiffView, FileTree, Avatar. Their sources stand in Outreach's `src/Outreach.Ui/`. A port drops Outreach's `.resx`
strings for literals.

## Decisions

Those of the plan stand in [plan/00-cto-plan.md](plan/00-cto-plan.md) §10, later ones in `ledger/decisions.md`.

1. **Alba 8, Marten 9, Wolverine 6** at their newest patch, since the brief names these majors. Newer ones exist.
2. **`Microsoft.Bcl.Cryptography` is referenced directly.** The version OpenIdConnect brings along has a known
   vulnerability (GHSA-jhxf-6qff-p2jg), which fails the build.
3. **The design system is a project of its own,** `Crawlstone.Ui` with `Crawlstone.Ui.Tests`, as in Outreach. The rest is
   one host.
4. **Schema changes are applied on startup** in every environment.
5. **Closed by default.** Every endpoint needs a key or the required group unless it is opened by name.
6. **A session lasts 12 hours and doesn't slide.** The groups are read at sign-in alone, so someone removed from the
   group keeps access until then.
7. **The fake admin** signs in only in Development, with `Crawlstone:DevelopmentSignIn` on and no Authentik setting
   filled in. With the switch on anywhere else, Crawlstone refuses to start. `appsettings.Development.json` switches it
   on.
8. **An API request without a key answers 401** as problem+json, a page request without a session goes to Authentik.
9. **Chrome for Testing is pinned** by version and checksum. It has no arm64 build, so the image is linux/amd64 only.
10. **SearXNG is pinned** to a dated tag. Its limiter is off, since only Crawlstone calls it.
11. **Left out on purpose:** Outreach's server-side session store and its permission catalog.

## Agents in the cloud

- `.claude/settings.json` registers the marketplaces of the skills, but a headless session ignores it. `CLAUDE.md`
  therefore names the paths of our own in a checkout of Maxi10022/agent-skills too; it does without the others.
- A session rooted outside this folder doesn't run the SessionStart hook. Run `scripts/dev-services.sh` there.
- `docker build` in the cloud VM needs its certificate, `--network host` and an https mirror of Ubuntu's archive, in a
  copy of the `Dockerfile` that is never committed.

## The public suffix list

`src/Crawlstone.Engine/Infrastructure/Urls/Suffixes/public_suffix_list.dat` is a copy of
<https://publicsuffix.org/list/public_suffix_list.dat> (MPL 2.0), kept unchanged. To refresh it, download the list over
that file, run the tests and commit it.
