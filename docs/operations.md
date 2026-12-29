---
description: Upgrade, back up and restore a running Crawlstone, size its memory, and fix what goes wrong.
---

# Operations

The commands here are for Docker Compose. Run them in the folder with your `.env`: `crawlstone`, which the installer
made, or `deploy` in a checkout. With plain `docker run`, the commands for
[backups and upgrades](install/docker.md#run-it-from-day-to-day) differ. For anything else:

| Docker Compose | Plain Docker |
|---|---|
| `docker compose exec crawlstone` | `docker exec crawlstone` |
| `docker compose exec -T postgres` | `docker exec -i crawlstone-postgres` |
| `docker compose logs crawlstone` | `docker logs crawlstone` |
| `docker compose up -d` after a change in `.env` | [create the container again](install/docker.md#upgrade-or-change-a-setting), a restart isn't enough |

Run only one `crawlstone` container. Its limits count within one process, so a second one would double them. To monitor
it, ask `/health/ready` and look at the status code. `Degraded` answers 200 too and means that Chrome runs without its
[sandbox](#chromes-sandbox). `BROWSER_SANDBOX=on` rules that out: pages that need Chrome then fail instead.

## Upgrades

1. [Back up](#backup-and-restore) the database. It is the only way back.
2. Get the new version. In a checkout that is `git pull && docker compose build` instead.

   ```bash
   version=1.0.0-beta.1    # the one you want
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

Back up the database every day. Keep the certificate and its password too, but somewhere else.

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

The sandbox contains a page that breaks out of Chrome. It needs `chrome/seccomp.json` under the
container's `security_opt`. `BROWSER_SANDBOX` decides what happens without it:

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

## Network

Crawlstone needs http and https to the whole internet. It refuses pages at private addresses, and
`FETCH_ALLOWED_PRIVATE_HOSTS_0` opens a single host.

In a container or behind a NAT, set `FETCH_REFUSED_ADDRESSES_0` to the server's public address, and `_1` to a second
one. For sites on the same server that you want to fetch, set `FETCH_ALLOWED_PRIVATE_HOSTS_0`.

The other settings for the way out are under [Fetching pages](configuration.md#fetching-pages).

## New certificate

You only need one if somebody else got hold of the old. Its end date doesn't matter.

1. Back up the database, and make a certificate in an empty folder. The last command prints its base64 text.

   ```bash
   openssl req -x509 -newkey rsa:3072 -noenc -days 3650 -subj "/CN=crawlstone-data-protection" -keyout key.pem -out cert.pem
   openssl pkcs12 -export -inkey key.pem -in cert.pem -out crawlstone.p12 -passout pass:<password>
   shred -u key.pem cert.pem
   base64 -w0 crawlstone.p12
   ```

2. In `.env`, move today's values to `ENCRYPTION_PREVIOUS_CERTIFICATES_0_PKCS12` and
   `ENCRYPTION_PREVIOUS_CERTIFICATES_0_PASSWORD`. Enter the new ones as `ENCRYPTION_CERTIFICATE` and
   `ENCRYPTION_CERTIFICATE_PASSWORD`, and run `docker compose up -d`. The log says `The current certificate has
   taken over the keys of the one it replaced`. Nobody is signed out and no secret is lost.
3. Remove the two variables for the previous certificate and run `docker compose up -d` again. Keep the old
   certificate as long as you keep backups from before.

If you skip step 2, Crawlstone doesn't start and names the certificate it misses by its SHA-1 number. This prints the
number of a file:

```bash
openssl pkcs12 -in crawlstone.p12 -nokeys -passin pass:<password> | openssl x509 -noout -fingerprint -sha1
```

**If the old certificate is gone for good,** set `ENCRYPTION_LOST_CERTIFICATES_0` to that number without colons, and
leave it set. Everybody signs in again, the local admin with a recovery code if two-factor sign-in is on. Lost are the
credentials of the model, the proxies and a provider saved in the dashboard, running jobs with a webhook or their own
headers, and the webhook signing secret. No webhook is sent until you set a new one.

## Troubleshooting

`docker compose logs crawlstone` shows the log.

| You see | Do |
|---|---|
| The container restarts again and again | `docker compose logs crawlstone \| grep -e 'Hosting failed to start' -e 'Unhandled exception' \| tail -1`. It is mostly a setting |
| A blank page after a deployment | `https://<domain>/_framework/blazor.web.js` must answer 200. If it does, look at the browser's console |
| "Crawlstone can't read a stored secret" | its certificate was given up as lost; enter the secret again |
| Somebody can't sign in | [When you are locked out](dashboard/sign-in.md#when-you-are-locked-out) |
| Search answers 503 | the engines block the server's address. Wait, update SearXNG, or enter a key for Brave or Serper |
| A change of `searxng/settings.yml` does nothing | restart the `searxng` container |
| "The browser did not start" | the log has Chrome's reason; with `BROWSER_SANDBOX=on` see [Chrome's sandbox](#chromes-sandbox) |
| Callers get 429 | the key's own limit, or `LIMITS_REQUESTS_PER_MINUTE` |
