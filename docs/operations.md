# Operations

How to run Crawlstone on a server with Dokploy, behind its Traefik. Agents build and test all of this and never deploy.
What each setting does stands in `.env.example`; this guide says which ones matter and why.

## What runs

| Service | What | Keeps |
|---|---|---|
| `crawlstone` | the API, the dashboard, a Chrome, and a process per document it reads | nothing |
| `postgres` | everything: keys, settings, jobs, the request log, files | the volume `postgres-data` |
| `searxng` | the default search provider | nothing |

Run one `crawlstone` only: limits per key count per instance.

## Before you start

- **A server** with linux/amd64, since Chrome for Testing has no arm64 build. 8 GB of memory is comfortable: Crawlstone
  may take 4 GB, and Postgres and SearXNG need some too. [Memory](#memory) says how to size it.
- **A domain**, such as `crawlstone.example.com`, that points to the server.
- **An Authentik application** with an OAuth2/OpenID provider:
  - redirect URIs `https://<domain>/signin-oidc` and `https://<domain>/signout-callback-oidc`
  - the scopes `openid`, `profile` and `email`; `profile` brings the groups
  - a group `crawlstone-admins` with the people who may open the dashboard, each a direct member

  [plan/HANDOVER.md](plan/HANDOVER.md#1-authentik-the-group-and-the-application) goes through Authentik's pages field by field.
- **A certificate** that encrypts the key ring in Postgres. It never leaves Crawlstone, so make it yourself:

  ```bash
  openssl req -x509 -newkey rsa:3072 -noenc -days 3650 -subj "/CN=crawlstone-data-protection" -keyout key.pem -out cert.pem
  openssl pkcs12 -export -inkey key.pem -in cert.pem -out crawlstone.p12 -passout pass:<password>
  base64 -w0 crawlstone.p12
  ```

  Take a password of digits and letters, `openssl rand -hex 32` for example. Keep `crawlstone.p12` and its password
  somewhere safe, apart from the database backups, and delete the key that has no password: `shred -u key.pem cert.pem`.
  Without `crawlstone.p12` every session ends, and every secret in the database is lost: the keys and passwords entered
  in the dashboard, and the one that signs the webhooks.

## First deployment on Dokploy

1. **Create a service of type Docker Compose** from this repository, compose path `docker-compose.yml`. Not "Stack":
   Swarm neither builds images nor knows `security_opt`.
2. **Switch on Isolated Deployments.** On the shared `dokploy-network` another project may have a service called
   `postgres` too, and Crawlstone could reach that one.
3. **Enter the environment.** Dokploy writes it to `.env`, which `docker-compose.yml` reads:

   ```bash
   POSTGRES_PASSWORD=<openssl rand -hex 32>
   SEARXNG_SECRET=<openssl rand -hex 32>
   Crawlstone__Authentik__Authority=https://<authentik>/application/o/crawlstone/
   Crawlstone__Authentik__ClientId=<client id>
   Crawlstone__Authentik__ClientSecret=<client secret>
   Crawlstone__DataProtection__Certificate__Pkcs12=<the base64 text>
   Crawlstone__DataProtection__Certificate__Password=<password>
   Crawlstone__PublicUrl=https://<domain>
   ```

   Passwords of digits and letters alone, as above, save trouble: docker compose reads a `$` as the start of a variable
   and cuts a value at a space and `#`. A client secret with such characters stands in single quotes. The password of
   Postgres has to be a plain one, since it is a part of a connection string. It counts when the volume is first
   created. To change it later, change it in Postgres as well (`alter user crawlstone password …`).
4. **Add the domain** in the Domains tab: service `crawlstone`, container port `8080`, https with a certificate.
5. **Name Traefik's network.** Crawlstone believes the headers that say "this came over https" only from there. Without
   it the sign-in fails. The network is there after the first deployment, so deploy now, then look:

   ```bash
   docker inspect <crawlstone container> -f '{{range $name, $n := .NetworkSettings.Networks}}{{$name}} {{end}}'
   docker network inspect <the one that Traefik is in too> -f '{{range .IPAM.Config}}{{.Subnet}} {{end}}'
   ```

   Add that range to the environment, `Crawlstone__ForwardedHeaders__KnownNetworks__0=10.0.1.0/24` for example, and
   deploy again. Until then the log warns at each start. Crawlstone refuses `0.0.0.0/0`, with which anyone could claim
   any address.
6. **Ports.** The compose file also opens 8080, 5432 and 8888 on the server's loopback interface alone. When one is
   taken, set `CRAWLSTONE_PORT`, `POSTGRES_PORT` or `SEARXNG_PORT`.

A missing or wrong setting stops the start. The reason in the log names the setting and says what to write. It
writes the name as `Crawlstone:Section:Setting`; in the environment that is `Crawlstone__Section__Setting`. A setting
of the dashboard may be named by its label there.

```bash
docker logs <crawlstone container> 2>&1 | grep -E 'Hosting failed to start|Unhandled exception' | tail -1
```

### Without Dokploy

On a plain server, copy `.env.example` to `.env`, fill it in, and start all three containers from the checkout:

```bash
docker compose up -d --build
```

The proxy in front of Crawlstone is yours then: https, forwarded to `127.0.0.1:8080` with `X-Forwarded-For` and
`X-Forwarded-Proto`, and WebSockets for the dashboard. A proxy on the server itself reaches the container from the
gateway of its network, so that network is the one to name in step 5.

### Check it

```bash
curl https://<domain>/health/ready    # Healthy
```

Then look at the dashboard in a browser, after this and every later deployment: sign in, and the page Activity shows its
heading and the menu beside it. When the page is blank, this must say 200. If it does, the browser's console and Crawlstone's log
tell more:

```bash
curl -s -o /dev/null -w '%{http_code}\n' https://<domain>/_framework/blazor.web.js
```

Make a key on the page API keys, and try one of each:

```bash
key=crawlstone_…
api() { curl -sS "https://<domain>/api/v1/$1" -H "Authorization: Bearer $key" -H 'Content-Type: application/json' -d "$2"; }
api scrape '{"url":"https://example.com"}'
api scrape '{"url":"https://example.com","formats":["markdown",{"type":"screenshot"}]}'
api search '{"query":"postgres documentation","limit":3}'
```

The second answer says `"rung":"browser"`, and its screenshot link opens. Now ask `/health/ready` again: `Degraded`
means that Chrome runs without [its sandbox](#chromes-sandbox). When the search says that SearXNG found
nothing, its engines refuse the server's address: see [Troubleshooting](#troubleshooting).

## Settings: where they are

- **In the environment:** what Crawlstone needs to start. A change needs a deployment.
- **In the dashboard:** everything else. It holds at once, wins over the environment, and the audit log tells who
  changed what. Search keys, the LLM and proxies belong here, where they are stored encrypted.

## Network

- **Out.** Crawlstone needs https and http to the whole internet. Pages at private addresses are refused, the other
  containers and the server's own network among them. `Crawlstone__Fetching__AllowedPrivateHosts__0` opens a single
  host.
- **Behind a NAT** the server doesn't know its public address. Enter it in `Crawlstone__Fetching__RefusedAddresses__0`,
  or whoever has a key can have pages fetched from services that only trust it.
- **Through a forward proxy,** when that is the server's only way out: `Crawlstone__Egress__SystemProxy`. `NO_PROXY` is
  ignored: every page goes through that proxy. Close the proxy to your own network, since it resolves the names.
- **Postgres** is reached directly. Not through a pooler in transaction mode: Crawlstone listens for changed settings on
  a connection it keeps.

## Chrome's sandbox

Pages run code of strangers in Chrome. Its sandbox keeps that code locked up even when it breaks out of the page, and
needs a right that Docker refuses by default: to make namespaces. `deploy/chrome/seccomp.json` grants it, and
`docker-compose.yml` names that file. It is Docker's own profile with two more rules: new user, pid and network
namespaces are allowed, every other kind stays refused.

`Crawlstone__Browser__Sandbox` says what happens:

| Value | Chrome |
|---|---|
| `auto` (default) | has its sandbox. Where the system refuses one, it runs without: the log warns and `/health/ready` says `Degraded` |
| `on` | has its sandbox, or pages that need a browser fail |
| `off` | never has one |

Crawlstone learns it when it starts Chrome, which the first page that needs a browser makes it do.

**When the sandbox is refused,** look for the cause in this order:

1. The profile is not in use: `docker inspect <crawlstone container> -f '{{.HostConfig.SecurityOpt}}'` must show
   `seccomp=`. A stack or a custom command may have dropped it.
2. The server has no user namespaces: `sysctl user.max_user_namespaces` must not be 0.
3. AppArmor refuses them, as on Ubuntu from 23.10 on: `sysctl kernel.apparmor_restrict_unprivileged_userns` says 1, and
   `journalctl -k | grep -i apparmor` shows the refusal. Setting it to 0 allows them to every program on the server, so
   weigh it. An AppArmor profile of your own for this container (`security_opt: apparmor=…`) with the rule `userns,` is
   narrower.

Without the sandbox Crawlstone still runs without root, and Chrome gets none of Crawlstone's secrets in its environment.
But code that breaks out of a page could then read what Crawlstone's process may read. Once it works, set `on`, so that
an upgrade of the server can't take the sandbox away quietly.

The profile is a copy, so take the new one from [moby/profiles](https://github.com/moby/profiles) now and then, and add
the last two rules again.

## Memory

`CRAWLSTONE_MEMORY` (default `4g`) bounds Crawlstone, its Chrome and the reading of documents together. **4 GB is the
least.**

| Part | Takes |
|---|---|
| Crawlstone itself | 0.1 GB idle, up to 1 GB under load; one very large page up to 1.5 GB for a moment |
| Chrome | 0.35 GB for the first page, 100 to 300 MB for each further one, more for heavy pages |
| A PDF or Word document | a process of its own, up to 1 GB, usually under 0.3 GB |

Measured with 4 GB: 40 heavy pages with full-page screenshots, 12 callers at once and 4 pages in Chrome, a PDF after
each. The peak was 3.4 GB and nothing failed.

For more at once raise the memory first, then `Pages at once` (Settings, Browser): some 0.5 GB for each heavy page. By
itself Crawlstone reads one document at a time with 4 GB and two with 6 GB (`Crawlstone__Content__ParallelDocuments`).

Frames count: every site a page frames has a process of Chrome of its own. In the image with 4 GB, pages with 20 heavy
frames each (some 40 MB a frame) fitted 4 at once; a page with 100 such frames didn't fit even alone.

When the memory runs out, the kernel ends a process, mostly a page of Chrome. The page it was reading fails as
`unprocessable`, "crashed the browser's tab", and is not tried again, in a job neither: ask for it again. A small page
read beside a huge one can be hit too. If the kernel ends Crawlstone itself, Docker starts the same container anew and
jobs go on after some 10 seconds. In a container that was created anew, as at a new deployment after such an end, they
wait some 80 seconds. No job is lost either way. `docker inspect <crawlstone container> -f '{{.State.OOMKilled}}'` tells
that something was ended.

## Health, logs, telemetry

- **`/health/live`** answers while the process runs. Docker asks it every 10 seconds. Docker alone doesn't restart an
  unhealthy container, only one that ended.
- **`/health/ready`** also needs Postgres and the loaded settings. Point your monitoring here, by the status code:
  `Degraded` comes with 200 too and only says that Chrome has no sandbox. Each such call also logs a warning. SearXNG
  and proxies are not part of it: without them the rest of Crawlstone works.
- **Logs** go to the console, never with keys or secrets. In production each line is JSON, but for what JasperFx
  and .NET print themselves: the search for commands at each start, a failed start, and commands such as `db-patch`.
  Docker keeps the last 100 MB of each container.
- **Traces, metrics and logs** go to `OTEL_EXPORTER_OTLP_ENDPOINT` when it is set. None of them
  names a site or an address: the request log in the dashboard has those, by the request's id. When the
  collector doesn't answer, Crawlstone works on and warns once an hour.

## Stop, restart, start

A stop gives running work 30 seconds (`Crawlstone__Shutdown__GracePeriod=00:00:30`: hours, minutes, seconds, up to 10
minutes), and Docker kills after 45 (`CRAWLSTONE_STOP_SECONDS=45`). Whoever raises the first raises the second too: it
has to be 15 seconds longer, or Crawlstone doesn't start. Crawlstone needs up to 12 of them to end Chrome and to write
what is left.

While it stops, `/health/ready` and new requests that start work are answered with 503, and reading goes on. What
outlasts the 30 seconds is cut off. Jobs are stored, and go on after the start where they were.

A start takes about 3 seconds with an existing database. It creates what is missing in the database, also after an
upgrade. A deployment replaces the container, so callers see errors for these seconds.

## Upgrades

1. Back up the database. There is no way back to an older version except that backup.
2. Deploy. Crawlstone changes its tables and indexes itself while it starts.

### An upgrade that builds an index

Crawlstone builds new indexes at its start, before it answers, and takes the time it needs: seven indexes on 3 million
entries of the request log took about 40 seconds. The log says when it begins. Until `/health/ready` answers, Crawlstone
is away; don't stop it meanwhile, or the next start begins anew. Nothing is lost then: the indexes are made whole or not
at all. For most upgrades there is nothing more to do.

An old Crawlstone that still runs with an open transaction can hold the update up. Stop it first; compose does so by
itself.

**Without the wait: build them first,** while the old version still runs. In a checkout of the new version on the
server, build its image and ask it, with the environment and the network of the Crawlstone that runs:

```bash
docker build -t crawlstone-next .
(umask 077; docker inspect -f '{{range .Config.Env}}{{println .}}{{end}}' <crawlstone container> > crawlstone.env)
docker run --rm --env-file crawlstone.env --network container:<crawlstone container> --entrypoint sh crawlstone-next -c \
  'dotnet Crawlstone.dll db-patch /tmp/patch.sql -d marten://store/ >&2 && cat /tmp/patch.sql' > patch.sql
rm crawlstone.env    # it holds the secrets
```

`patch.sql` holds what the new version would change, and nothing has changed yet. When the command says that there is no
such file, there is nothing to change. Take its `CREATE INDEX` lines alone, make each a `CREATE INDEX CONCURRENTLY`, which doesn't block the log, and run them one by one:

```bash
grep '^CREATE INDEX' patch.sql | sed 's/^CREATE INDEX/CREATE INDEX CONCURRENTLY/' > indexes.sql
docker exec -i <postgres container> psql -U crawlstone -d crawlstone < indexes.sql
docker exec <postgres container> psql -U crawlstone -d crawlstone -c \
  "select indexrelid::regclass from pg_index where not indisvalid"
```

The last command must list nothing. Drop an index it names, and build it again. Then deploy: Crawlstone finds the
indexes and starts as usual. An index on a column or table that is itself new can't be built first; those are small.

### Versions in this repository

- **Chrome** is pinned in the `Dockerfile` by version and checksum. `ChromeIdentity.cs` has to follow with the major
  version and the brands of `sec-ch-ua`, and tests compare both. Move it every few weeks: old versions have known holes.
- **SearXNG** is pinned in `docker-compose.yml`. Move it when engines stop answering.
- **Postgres** takes its minor versions with each pull of the image. A new major version needs a dump and a restore.

## New certificate

The certificate of the key ring needs no change as long as nobody else has it: Crawlstone doesn't look at its end date.
To replace it all the same:

1. Make a new one with the commands [above](#before-you-start), in an empty folder: they would write over the old
   `crawlstone.p12`. And back up the database.
2. Move the two values of today into `Crawlstone__DataProtection__PreviousCertificates__0__Pkcs12` and
   `Crawlstone__DataProtection__PreviousCertificates__0__Password`, and enter the new ones as `…__Certificate__Pkcs12`
   and `…__Certificate__Password`. Deploy.
3. Crawlstone encrypts its keys with the new certificate at this start, and the log says so: `The current certificate
   has taken over the keys of the one it replaced`. Everybody stays signed in, and every secret stays.
4. Take the two `PreviousCertificates` out again and deploy. Keep the old certificate for as long as you keep backups
   from before step 2.

Whoever forgets step 2 gets no damage: Crawlstone doesn't start, and the log names the certificate it misses by its
SHA-1 number
(`openssl pkcs12 -in crawlstone.p12 -nokeys -passin pass:<password> | openssl x509 -noout -fingerprint -sha1` prints
that of a file, with colons).

**The old certificate is gone for good.** Set `Crawlstone__DataProtection__LostCertificates__0` to that number, without
colons, and deploy. Leave it set from then on, or Crawlstone asks for that certificate again. Crawlstone starts, everybody has to sign in again, and these are lost: the keys of search providers and
the language model, the passwords of proxies, running jobs with a webhook or headers of their own, and the secret that
signs webhooks. No webhook leaves before a new one stands in Settings, Webhooks.

## Backup and restore

All data is in Postgres. Back up two things, apart from each other: the database, and the certificate with its password.

```bash
docker exec <postgres container> pg_dump -U crawlstone -Fc crawlstone > crawlstone.dump
```

Restore into an empty database while `crawlstone` is stopped:

```bash
docker stop -t 45 <crawlstone container>
docker exec -i <postgres container> sh -c \
  'dropdb -U crawlstone --force crawlstone && createdb -U crawlstone crawlstone && pg_restore -U crawlstone -d crawlstone --exit-on-error' < crawlstone.dump
docker start <crawlstone container>
```

Dokploy's volume backups work for `postgres-data` too. Let them stop the container meanwhile, or the copy may be torn.

## What is kept, and how long

| What | Until | Setting |
|---|---|---|
| Request log | 30 days | Retention, Request log |
| Screenshots and PDFs of scrapes, whose links need no key | 24 hours | Retention, Files |
| Pages and files of a job | 24 hours after its end | Jobs, Results |
| Cached pages | 7 days | Cache, Kept for |
| Audit log | forever | Retention, Audit log |

Expired pages of jobs are deleted every minute, all else hourly and at each start. The jobs themselves stay, without
their pages. Postgres reuses the space of deleted rows and doesn't give it back to the disk.

## Troubleshooting

| You see | Do |
|---|---|
| The container starts again and again | `docker logs <crawlstone container> 2>&1 \| grep -e 'Hosting failed to start' -e 'Unhandled exception' \| tail -1` says why: mostly a setting |
| Sign-in ends in an error, or Authentik says the redirect URI is wrong and shows `http://` | `Crawlstone__ForwardedHeaders__KnownNetworks__0` doesn't name Traefik's network |
| Signed in, but "no access" | the person is not in `crawlstone-admins`, or the provider leaves out the groups; sign in again after a change |
| "Sign-in failed" after Authentik asked for the password | the log says why. `invalid_client`: the client secret is wrong. Something about the issuer: the authority isn't the one the provider shows |
| "Must be entered again" at a secret in the settings | its [certificate](#new-certificate) was given up as lost; enter the secret again |
| Search answers 503, "engines it asked did not answer" | engines block addresses of data centers now and then. Wait, move SearXNG, or enter a key for Brave or Serper |
| A change of `deploy/searxng/settings.yml` does nothing | restart the `searxng` container; it reads the file at its start |
| "The browser did not start" | the log has Chrome's reason; with `Crawlstone__Browser__Sandbox=on` see [Chrome's sandbox](#chromes-sandbox) |
| Callers get 429 | the key's limit, or `Limits` in the settings |
