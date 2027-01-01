---
description: Upgrade, back up and restore a running Crawlstone, size its memory, and fix what goes wrong.
---

# Operations

The commands here are for Docker Compose. Run them in the folder with your `.env`: `crawlstone`, which the installer
made, or `deploy` in a checkout. In [Dokploy](install/dokploy.mdx#upgrade-or-change-a-setting) and other tools you
deploy, restart and read logs in the tool itself. For a command inside a container, open its terminal there and leave
out `docker compose exec`.

Run only one `crawlstone` container. Its limits count within one process, so a second one would double them. To monitor
it, ask `/health/ready` and look at the status code. `Degraded` answers 200 too and means that Chrome runs without its
[sandbox](#chromes-sandbox). `BROWSER_SANDBOX=on` rules that out: pages that need Chrome then fail instead.

## Upgrades

1. [Back up](#backup-and-restore) the database. It is the only way back.
2. Get the new version. In a checkout that is `git pull && docker compose build` instead.

   ```bash
   version=1.0.0-beta.6    # the one you want
   source=https://raw.githubusercontent.com/crawlstone/crawlstone/v$version/deploy
   curl -fsSL "$source/compose.yml" -o compose.yml &&
     curl -fsSL "$source/chrome/seccomp.json" -o chrome/seccomp.json &&
     curl -fsSL "$source/searxng/settings.yml" -o searxng/settings.yml &&
     sed -i "s/^CRAWLSTONE_VERSION=.*/CRAWLSTONE_VERSION=$version/" .env &&
     docker compose pull
   ```

3. Start it with `docker compose up -d --no-build --wait && docker compose restart searxng`. SearXNG reads its settings
   only when it starts.

Crawlstone updates its tables while it starts, and builds new indexes before it answers. That takes about 40 seconds for
3 million entries in the request log. Don't stop it meanwhile.

### Build indexes ahead

With a large database you can build the new indexes between steps 2 and 3, while the old version still runs, and skip
that wait:

```bash
docker compose run --rm --no-deps -T --entrypoint sh crawlstone -c \
  'dotnet Crawlstone.dll db-patch /tmp/patch.sql -d marten://store/ >&2 && cat /tmp/patch.sql' > patch.sql
grep '^CREATE INDEX' patch.sql | sed 's/^CREATE INDEX/CREATE INDEX CONCURRENTLY/' > indexes.sql
docker compose exec -T postgres psql -U crawlstone -d crawlstone < indexes.sql
docker compose exec -T postgres psql -U crawlstone -d crawlstone -c \
  "select indexrelid::regclass from pg_index where not indisvalid"
```

"No such file" means nothing has to change. The last command must list nothing: drop an index it names and build it
again. An index on a new table or column can't be built ahead.

## Backup and restore

Back up the database every day. Keep a copy of `ENCRYPTION_KEY` too, but somewhere else.

```bash
docker compose exec -T postgres pg_dump -U crawlstone -Fc crawlstone > crawlstone.dump
docker compose exec -T postgres pg_restore -l < crawlstone.dump | grep -c 'TABLE DATA'    # above 30
```

To restore, stop Crawlstone, replace the database and start again. Try it once before you depend on it.

```bash
docker compose stop crawlstone
docker compose exec -T postgres sh -c \
  'dropdb -U crawlstone --force crawlstone && createdb -U crawlstone crawlstone && pg_restore -U crawlstone -d crawlstone --exit-on-error' < crawlstone.dump
docker compose up -d --wait
```

## Stop and restart

When you stop Crawlstone, running work gets 30 seconds to finish. Jobs go on after the next start. During an upgrade,
callers see errors for a few seconds. [`SERVER_SHUTDOWN_GRACE_PERIOD`](configuration.md#server) changes the 30 seconds.

## Memory

`CRAWLSTONE_MEMORY` (default and minimum `4g`) covers Crawlstone, Chrome and document reading together.

| Part | Takes |
|---|---|
| Crawlstone | up to 1 GB under load, 1.5 GB for a moment on a very large page |
| Chrome | 0.35 GB for the first page, 0.1 to 0.3 GB for each further one, more with many frames |
| A PDF or Office file | up to 1 GB, usually under 0.3 GB |

Raise the memory before `BROWSER_MAX_PAGES`: about 0.5 GB per heavy page. When memory runs out, the
kernel usually ends one page, which fails with "crashed the browser's tab". If it ends Crawlstone itself, jobs go on
after the restart. `docker inspect $(docker compose ps -q crawlstone) -f '{{.State.OOMKilled}}'` tells.

## Chrome's sandbox

Crawlstone opens pages of strangers in Chrome. If one of them takes Chrome over through a security hole, the sandbox
keeps it away from the rest of the container, and so from your settings and database. Docker forbids Chrome to build that
sandbox, unless the container gets a seccomp profile that allows it: a list of what a program may ask the kernel for.

The installer, `compose.yml` and the Dokploy template bring that profile. A Dokploy application, a Swarm stack, Coolify
and the [file for other tools](install/services.md) don't. There Crawlstone works the same, and Docker's own walls
around the container remain. If you fetch pages you don't trust,
[turn the sandbox on for the whole server](#turn-it-on-for-the-whole-server).

`BROWSER_SANDBOX` decides what happens without it:

| Value | Chrome |
|---|---|
| `auto` (default) | runs without a sandbox where the server refuses one, warns, and `/health/ready` says `Degraded` |
| `on` | has a sandbox, or pages that need a browser fail |
| `off` | never has one |

When the server refuses it, check in this order:

1. `docker inspect $(docker compose ps -q crawlstone) -f '{{.HostConfig.SecurityOpt}}'` shows `seccomp=`.
2. `sysctl user.max_user_namespaces` isn't 0.
3. `sysctl kernel.apparmor_restrict_unprivileged_userns` is 1, as on Ubuntu from 23.10. Setting it to 0 opens user
   namespaces to every program on the server. An AppArmor profile for this container with the rule `userns,` is
   narrower.

### Turn it on for the whole server

Where a service can't set a seccomp profile, Docker can give one to all containers:

1. Save the profile on the server:

   ```bash
   sudo curl -fsSL https://raw.githubusercontent.com/crawlstone/crawlstone/v1.0.0-beta.6/deploy/chrome/seccomp.json \
     -o /etc/docker/crawlstone-seccomp.json
   ```

2. Add this line to `/etc/docker/daemon.json`. Keep what is there already, and create the file if it is missing:

   ```json
   { "seccomp-profile": "/etc/docker/crawlstone-seccomp.json" }
   ```

3. Restart Docker with `sudo systemctl restart docker`. This interrupts every container on the server.
4. Take a screenshot in the Playground, and ask `/health/ready`. It says `Healthy` in place of `Degraded`.

> [!WARNING]
> This applies to every container on the server that sets no profile of its own. All of them may then create user
> namespaces, which Docker otherwise forbids because they make holes in the kernel easier to reach.

## Network

Crawlstone needs http and https to the whole internet. It refuses pages at private addresses, and
`FETCH_ALLOWED_PRIVATE_HOSTS_0` opens a single host.

In a container or behind a NAT, set `FETCH_REFUSED_ADDRESSES_0` to the server's public address, and `_1` to a second
one. For sites on the same server that you want to fetch, set `FETCH_ALLOWED_PRIVATE_HOSTS_0`.

The other settings for the way out are under [Fetching pages](configuration.md#fetching-pages).

## Replace the encryption key

Only needed when somebody else got hold of it.

1. Back up the database.
2. Move the old value to `ENCRYPTION_PREVIOUS_KEYS_0`, and put a new one from `openssl rand -hex 32` into
   `ENCRYPTION_KEY`. Start Crawlstone with both. The log says `The current encryption key has taken over the secrets of
   the one it replaced`. Nobody is signed out and no secret is lost.
3. Remove `ENCRYPTION_PREVIOUS_KEYS_0` and start again. Keep the old key as long as you keep backups from before.
   If your tool starts the new container before it stops the old one, restart once more before this step.

If you skip step 2, Crawlstone doesn't start, and the log names the key it misses by its id, which has 16 characters.

**If the old key is gone for good,** set `ENCRYPTION_LOST_KEYS_0` to the id from the log, and leave it set. Everybody
signs in again, the local admin with a recovery code if two-factor sign-in is on. Lost are the
credentials of the model, the proxies and a provider saved in the dashboard, running jobs with a webhook or their own
headers, and the webhook signing secret. No webhook is sent until you set a new one.

## Traces, metrics and logs

Crawlstone sends all three over OTLP, the protocol of OpenTelemetry, once it knows a collector:

```bash
OTEL_EXPORTER_OTLP_ENDPOINT=http://collector:4317
```

Port 4318 needs `OTEL_EXPORTER_OTLP_PROTOCOL=http/protobuf` too. The
[OpenTelemetry Collector](https://opentelemetry.io/docs/collector/) passes everything on, for example to Tempo,
Prometheus and Loki. A service that takes OTLP itself, such as Grafana Cloud, needs no collector: set its address, the
protocol and `OTEL_EXPORTER_OTLP_HEADERS` with its key.

- These are [environment variables](configuration.md#logs-and-telemetry) only. Restart Crawlstone after a change.
- At the default log levels, what is sent names no page you scrape, no search words, no API key and no address of a
  caller. Error messages are sent with addresses, long ids and everything in quotes masked, as in
  `Connection refused ([…])`. Where a message can be the words of a page or a provider, its type and stack trace are
  sent without it. The container's own log has every message in full.
- When nothing arrives, the log says `Telemetry does not reach the collector`.

## Troubleshooting

`docker compose logs crawlstone` shows the log.

| You see | Do |
|---|---|
| The container restarts again and again | `docker compose logs crawlstone \| grep -e 'Hosting failed to start' -e 'Unhandled exception' \| tail -1`. It is mostly a setting |
| Only the logo after a deployment | `https://<domain>/_framework/blazor.web.js` must answer 200. If it does, look at the browser's console |
| "Crawlstone can't read a stored secret" | its key was given up as lost; enter the secret again |
| Somebody can't sign in | [When you are locked out](dashboard/sign-in.md#when-you-are-locked-out) |
| Search answers 503 | the engines block the server's address. Wait, update SearXNG, or enter a key for Brave, Serper or Litescrape |
| Hits have nothing to do with the search | SearXNG asks Bing. Take the `engines` of the current [settings.yml](https://github.com/crawlstone/crawlstone/blob/main/deploy/searxng/settings.yml) and restart it |
| A change of `searxng/settings.yml` does nothing | restart the `searxng` container |
| "The browser did not start" | the log has Chrome's reason; with `BROWSER_SANDBOX=on` see [Chrome's sandbox](#chromes-sandbox) |
| Callers get 429 | the key's own limit, or `LIMITS_REQUESTS_PER_MINUTE` |
