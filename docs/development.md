---
description: Run Crawlstone on your machine, test your change and keep what is pinned up to date.
---

# Development

Two commands bring up everything Crawlstone needs on your machine. You are signed in as a made-up administrator, so
there is no account, certificate or domain to set up.

## Run it

You need the .NET 11 SDK of `global.json`, Docker, and a Chrome or Chromium, such as the one
`./build.sh SetUpTestEnvironment` downloads.

```bash
docker compose up -d --wait            # Postgres and SearXNG
export CHROME_PATH=/path/to/chrome     # without it only plain HTTP fetching works
dotnet run --project src/Crawlstone -- --seed-demo=true --urls http://localhost:5080
```

Open <http://localhost:5080>. In an IDE such as Rider, set `CHROME_PATH` in the environment of the project `Crawlstone`
and start it from there instead of the last command.

- `--seed-demo=true` adds demo data once. Keep `--urls` behind it: as the last argument it ends the app with code 1.
- `/dev/ui` shows every component of the design system.
- `dotnet run` reads environment variables, not `.env`. Only docker compose reads `.env`.
- `DEVELOPMENT_SIGN_IN=false` switches the made-up administrator off, so you can work on the setup and the real sign-in.
- Development answers only at `localhost`, `127.0.0.1` and `[::1]`. To open it from another device, set `AllowedHosts` to
  the name you use there.
- `scripts/qa/serve.sh <port> <database>` runs a second Crawlstone on its own database.
- `docker build -f deploy/Dockerfile -t crawlstone .` builds the production image.

| Port | What |
|---|---|
| 5080 | `dotnet run` |
| 5432 | Postgres; database, user and password are `crawlstone` |
| 8888 | SearXNG |

If a port is taken, set `POSTGRES_PORT` or `SEARXNG_PORT` for docker compose, and give Crawlstone the new port in
`DATABASE_CONNECTION_STRING` or `SEARXNG_BASE_URL`.

## Clean up

`docker compose down` stops the services and keeps the data. When you are done with Crawlstone,
`docker compose down -v --rmi all` removes the data and the images too.

## Test it

```bash
./build.sh Test
```

The tests start their own Postgres and need about 4.5 GB of memory. Their browser is
[ungoogled-chromium](https://github.com/ungoogled-software/ungoogled-chromium), which
`./build.sh SetUpTestEnvironment` puts into `~/.cache/crawlstone`. For a test you start yourself, set `CHROME_PATH` to
the `chrome` in there. That is a build for Linux on x86-64; elsewhere run `dotnet test --solution Crawlstone.slnx` with
a Chrome of your own.
`CRAWLSTONE_LIVE=1` adds the tests that ask real sites. `scripts/qa/offline-suite.sh` runs the suite with the internet
cut off.

- **Markdown quality** is held by `Testing/Corpus/<case>/` in the Engine's tests: `input.html` and `expected.md`. A
  difference writes `actual.md` beside them.
- **A flaky test is a defect.** Find its cause; never wait longer.

## Work on these docs

`npm ci && npm run dev` in `docs/` shows this site, with Node 22.12 or newer. `npm run build` fails on a dead link. A
new page needs a line in `rspress.config.ts`. The look is in `styles/site.css`, and `index.mdx` is the home page.

## Build with Fallout

[Fallout](https://docs.fallout.build), the successor of NUKE, runs what is more than one command. `./build.sh --help`
lists the targets. Each topic is a component in `build/Components/`, an interface that `Build` takes on. The same
targets run on GitHub: the workflows are generated from `build/Workflows/` whenever the build runs on your machine, so
commit them with it.

## Release a version

Push a tag to the commit on `main`, such as `git tag v1.2.0 && git push origin v1.2.0`. The release workflow
builds the image, installs it as on a server, and publishes it as `1.2.0` on GitHub and Docker Hub, with a GitHub
release. The newest version is also `1.2` and `latest`. Then it starts the docs workflow. A tag such as `v1.2.0-rc.1`
publishes only that image and a prerelease, and its docs only while there is no stable version.

- Before you tag, set the new version in every guide and the README: `git grep -n 1.0.0-beta.6 README.md docs deploy` finds
  the places. If the tag of SearXNG in `compose.yml` has changed, set that one in `docs/install/` too.
- The secrets `DOCKERHUB_USERNAME` and `DOCKERHUB_TOKEN` sign in to Docker Hub. The token needs the scope "Read &
  Write". Renew it when it expires.
- The secret `INDEX_NOW_KEY`, 32 hexadecimal digits you make up or have [Bing](https://www.bing.com/indexnow/getstarted)
  generate, lets the docs workflow tell Bing and others through IndexNow which pages changed. Without it nothing is
  submitted. A failed submission isn't repeated and leaves the run green, with a red mark at its step.
- The description on Docker Hub is written there by hand and names no version, so a release leaves it as it is.
- The tests don't run there, so run them before. `./build.sh CheckInstall` tries the installation on your machine.
- Delete a tag whose run failed for good before its release was out. It counts as a version otherwise.

## Update what is pinned

| What | How |
|---|---|
| Chromium | version and checksum in `deploy/Dockerfile`, then `MajorVersion` and `Brands` in `ChromeIdentity`. Every few weeks. |
| Test browser | version and checksum in `build/Tools/TestBrowser.cs`, together with Chromium |
| License texts | `python3 scripts/generate_licenses.py`, after a build with other packages or another Chromium |
| Fallout | the version in `build/_build.csproj` and `.config/dotnet-tools.json`, then `dotnet restore build` for the lock file |
| SearXNG | the tag in `compose.yml`, when its engines stop answering |
| Public suffix list | download <https://publicsuffix.org/list/public_suffix_list.dat> over `public_suffix_list.dat`, never edit it |
| Seccomp profile | the new one from [moby/profiles](https://github.com/moby/profiles), plus the last two rules of ours |
| .NET | afterwards run `scripts/qa/table-end.js` against a running app |
| FluentAssertions | stays on 7: from 8 on it isn't free |

## In Claude Code's cloud VM

- Chrome is at `/opt/pw-browsers/chromium`.
- Start `dockerd` first where Docker isn't running, then the services as above. SearXNG finds nothing there, since its
  container doesn't reach the VM's proxy.
- When Docker Hub answers 429, pull `public.ecr.aws/docker/library/postgres:18` or `mirror.gcr.io/gogost/gost:3.3.3`
  and tag it with its plain name.
- `docker build` needs the VM's certificate, `--network host` and an https mirror of Ubuntu's archive. Put them in a
  copy of `deploy/Dockerfile` that you never commit, and copy `deploy/Dockerfile.dockerignore` beside it as
  `<your copy>.dockerignore`. Without it `.env` and build output reach the build.
- The VM's proxy answers 502 for local sites. Start the app with `env -u HTTPS_PROXY -u https_proxy` to fetch one.
