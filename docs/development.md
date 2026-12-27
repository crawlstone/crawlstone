# Development

## Run it

You need the .NET 11 SDK of `global.json`, Docker, and Chrome for Testing in the version of `deploy/Dockerfile`.

```bash
scripts/dev-services.sh                # Postgres and SearXNG; `down` stops them and keeps the data
export CHROME_PATH=/path/to/chrome     # without it only plain HTTP fetching works, and browser tests fail
export SEARXNG_BASE_URL=http://127.0.0.1:8888
dotnet run --project src/Crawlstone -- --seed-demo=true --urls http://localhost:5080
```

You are signed in as a made-up administrator. `/dev/ui` shows every component.

- `--seed-demo=true` adds demo data once. Keep `--urls` behind it: as the last argument it ends the app with code 1.
- `dotnet run` reads environment variables, not `.env`. Only docker compose reads `.env`.
- `DEVELOPMENT_SIGN_IN=false` switches the made-up administrator off, for the setup and the real sign-in.
- `scripts/qa/serve.sh <port> <database>` runs a second Crawlstone on its own database.
- `docker compose up -d --build` runs the production image. It needs a filled-in `.env`, see
  [Operations](operations.md).

- `npm ci && npm run dev` in `docs/` shows this documentation as a site, with Node 22.12 or newer.

| Port | What |
|---|---|
| 5080 | `dotnet run` |
| 8080 | docker compose (`CRAWLSTONE_PORT`) |
| 5432 | Postgres; database, user and password are `crawlstone` |
| 8888 | SearXNG |

## Test it

```bash
dotnet test --solution Crawlstone.slnx
```

The tests start their own Postgres and need about 4.5 GB of memory. `CRAWLSTONE_LIVE=1` adds the tests that ask real
sites. `scripts/qa/offline-suite.sh` runs the suite with the internet cut off.

- **Markdown quality** is held by `Testing/Corpus/<case>/` in the Engine's tests: `input.html` and `expected.md`. A
  difference writes `actual.md` beside them.
- **A flaky test is a defect.** Find its cause; never wait longer.

## Update what is pinned

| What | How |
|---|---|
| Chrome | version and checksum in `deploy/Dockerfile`, then `MajorVersion` and `Brands` in `ChromeIdentity`. Every few weeks. |
| SearXNG | the tag in `docker-compose.yml`, when its engines stop answering |
| Public suffix list | download <https://publicsuffix.org/list/public_suffix_list.dat> over `public_suffix_list.dat`, never edit it |
| Seccomp profile | the new one from [moby/profiles](https://github.com/moby/profiles), plus the last two rules of ours |
| .NET | afterwards run `scripts/qa/table-end.js` against a running app |
| FluentAssertions | stays on 7: from 8 on it isn't free |

## In Claude Code's cloud VM

- Chrome is at `/opt/pw-browsers/chromium`.
- A session started outside this folder doesn't run the SessionStart hook: run `scripts/dev-services.sh` yourself.
- When Docker Hub answers 429, pull `public.ecr.aws/docker/library/postgres:18` or `mirror.gcr.io/gogost/gost:3.3.3`
  and tag it with its plain name.
- `docker build` needs the VM's certificate, `--network host` and an https mirror of Ubuntu's archive. Put them in a
  copy of `deploy/Dockerfile` that you never commit, and copy `deploy/Dockerfile.dockerignore` beside it as
  `<your copy>.dockerignore`. Without it `.env` and build output reach the build.
- The VM's proxy answers 502 for local sites. Start the app with `env -u HTTPS_PROXY -u https_proxy` to fetch one.
