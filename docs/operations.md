# Operations

How to run Crawlstone on a server with Dokploy, behind its Traefik. `.env.example` explains every setting.

| Service | What | Keeps |
|---|---|---|
| `crawlstone` | API, dashboard, Chrome | nothing |
| `postgres` | keys, settings, jobs, logs, files | the volume `postgres-data` |
| `searxng` | the default search provider | nothing |

You need a linux/amd64 server with 8 GB of memory and a domain that points to it. Run one `crawlstone` only: limits count per instance.

## First deployment

### 1. The sign-in

Without a provider the first visitor creates the one local admin, so open the dashboard right after the first start. Go
on with step 2 then. For more people, or a sign-in you already have, add an OpenID Connect provider: now in the
environment, or later in the dashboard under Settings. A Crawlstone that starts with a provider has no local admin until
you make one with [`reset-admin`](#locked-out).

Any OpenID Connect provider will do that has a discovery document and puts a person's groups into the id token as a
claim of its own. Register a confidential client with these addresses:

- Redirect URI: `https://<domain>/signin-oidc`
- Redirect URI after a sign-out: `https://<domain>/signout-callback-oidc`

The `issuer` in the provider's discovery document, copied exactly, is the authority of step 3.

If the provider sends the groups only for a scope of their own, add it to `Crawlstone__OpenIdConnect__Scope`. If the
claim isn't called `groups`, set `Crawlstone__OpenIdConnect__GroupsClaim`. If the group isn't sent as
`crawlstone-admins`, set `Crawlstone__OpenIdConnect__RequiredGroup` to exactly what the token holds, such as an id or a
path.

With Authentik, for example:

1. Create the group `crawlstone-admins` and add people **directly**. Authentik doesn't report groups of groups.
2. Create an application with the slug `crawlstone` and an OAuth2/OpenID provider, client type Confidential:
   - Redirect URI, type Authorization: `https://<domain>/signin-oidc`
   - Redirect URI, type Post Logout: `https://<domain>/signout-callback-oidc`
   - Invalidation flow: `default-invalidation-flow`. With the other default, whoever signs out is signed in again at
     the next click.
3. Copy the client ID and secret. This prints the issuer:

```bash
curl -s https://<authentik>/application/o/crawlstone/.well-known/openid-configuration | head -c 100
```

### 2. The certificate

It encrypts the keys that protect sessions and stored secrets.

```bash
openssl req -x509 -newkey rsa:3072 -noenc -days 3650 -subj "/CN=crawlstone-data-protection" -keyout key.pem -out cert.pem
openssl pkcs12 -export -inkey key.pem -in cert.pem -out crawlstone.p12 -passout pass:<password>
base64 -w0 crawlstone.p12
shred -u key.pem cert.pem
```

Keep `crawlstone.p12` and its password safe, and apart from the database backups. Without them every secret entered in
the dashboard is lost.

### 3. Dokploy

Create a service of type **Docker Compose** (not Stack) from this repository with the path `docker-compose.yml`, and
switch on **Isolated Deployments**. Without it, Crawlstone could reach another project's `postgres`. Then enter the
environment:

```bash
POSTGRES_PASSWORD=<openssl rand -hex 32>
SEARXNG_SECRET=<openssl rand -hex 32>
Crawlstone__DataProtection__Certificate__Pkcs12=<the base64 text>
Crawlstone__DataProtection__Certificate__Password=<password>
Crawlstone__PublicUrl=https://<domain>
```

- With a provider add `Crawlstone__OpenIdConnect__Authority=<issuer>`, `…__ClientId=<client id>` and
  `…__ClientSecret=<client secret>`.
- Use passwords of digits and letters. Compose changes values with `$`, spaces or `#`; put such a client secret in
  single quotes.
- The Postgres password counts when the volume is first created. To change it later, change it in Postgres as well.
- Behind a NAT, set `Crawlstone__Fetching__RefusedAddresses__0=<public address>`. Otherwise whoever has a key can fetch
  pages from services that trust that address.

Under Domains add your domain: service `crawlstone`, port `8080`, https. Deploy. If a port is taken, set
`CRAWLSTONE_PORT`, `POSTGRES_PORT` or `SEARXNG_PORT`.

### 4. Traefik's network

Crawlstone must know whom to believe that a request came over https. Until then sign-in fails.

```bash
docker inspect <crawlstone container> -f '{{range $name, $n := .NetworkSettings.Networks}}{{$name}} {{end}}'
docker network inspect <the one Traefik is in too> -f '{{range .IPAM.Config}}{{.Subnet}} {{end}}'
```

Set `Crawlstone__ForwardedHeaders__KnownNetworks__0=<that range>` and deploy again.

### 5. Check it

```bash
curl https://<domain>/health/ready                                                            # Healthy
curl -s -o /dev/null -w '%{redirect_url}\n' https://<domain>/sign-in/provider | grep -o 'redirect_uri=[^&]*'   # with a provider: https%3A, not http%3A
```

Open `https://<domain>` and create the admin, who can turn on two-factor sign-in under **Account**, or sign in through the
provider. Then open **API keys** and issue a key. Try one of each:

```bash
key=crawlstone_…
api() { curl -sS "https://<domain>/api/v1/$1" -H "Authorization: Bearer $key" -H 'Content-Type: application/json' -d "$2"; }
api scrape '{"url":"https://example.com"}'
api scrape '{"url":"https://example.com","formats":["markdown",{"type":"screenshot"}]}'
api search '{"query":"postgres documentation","limit":3}'
```

Ask `/health/ready` again. If it still says `Healthy`, set `Crawlstone__Browser__Sandbox=on`, so that no server update
can quietly take the sandbox away. `Degraded` means Chrome runs [without it](#chromes-sandbox).

### 6. Finish

- **Back up** the database every day, see [Backup and restore](#backup-and-restore).
- **Monitor** `/health/ready` by its status code. For traces, metrics and logs set `OTEL_EXPORTER_OTLP_ENDPOINT`.
- **Proxies and the language model:** enter them in the dashboard and use the Test button beside them.
- **Search keys** go into the environment, see `.env.example`.

### Without Dokploy

Copy `.env.example` to `.env`, fill it in and run `docker compose up -d --build`. Your proxy then forwards https to
`127.0.0.1:8080` with `X-Forwarded-For`, `X-Forwarded-Proto` and WebSockets. In step 4 name the gateway's network.

## Settings

Settings are in the environment, and a change needs a deployment. The dashboard edits the sign-in and the language
model and rotates the webhook secret. What it stores holds at once and wins over the environment.

### Locked out

- **No password, or no code and no recovery code:** this prints a new password for the local admin, makes one where there
  is none, and turns their two-factor sign-in off. Restart Crawlstone afterwards if somebody else got in: it
  closes the tabs they have open.

  ```bash
  docker exec <crawlstone container> dotnet Crawlstone.dll reset-admin
  ```

- **A provider stored with wrong values:** sign in as the local admin and correct it. Or set
  `Crawlstone__IgnoreStoredSignIn=true` and deploy, so that the one from the environment counts, correct it, then remove
  the variable and deploy again.

A wrong or missing setting stops the start, and the log names it. `Crawlstone:Section:Setting` in the log is
`Crawlstone__Section__Setting` in the environment.

## Network

- Crawlstone needs http and https to the whole internet. It refuses pages at private addresses;
  `Crawlstone__Fetching__AllowedPrivateHosts__0` opens a single host.
- If a forward proxy is the only way out, set `Crawlstone__Egress__SystemProxy`. `NO_PROXY` is ignored. Close that
  proxy to your own network, since it resolves the names.
- Connect to Postgres directly, not through a pooler in transaction mode.

## Chrome's sandbox

The sandbox contains a page that breaks out of Chrome. It needs `deploy/chrome/seccomp.json`, which
`docker-compose.yml` names. `Crawlstone__Browser__Sandbox` decides what happens without it:

| Value | Chrome |
|---|---|
| `auto` (default) | runs without a sandbox where the server refuses one, warns, and `/health/ready` says `Degraded` |
| `on` | has a sandbox, or pages that need a browser fail |
| `off` | never has one |

When the server refuses it, check in this order:

1. `docker inspect <crawlstone container> -f '{{.HostConfig.SecurityOpt}}'` shows `seccomp=`.
2. `sysctl user.max_user_namespaces` isn't 0.
3. `sysctl kernel.apparmor_restrict_unprivileged_userns` is 1, as on Ubuntu from 23.10. Setting it to 0 opens user
   namespaces to every program on the server. An AppArmor profile for this container with the rule `userns,` is
   narrower.

## Memory

`CRAWLSTONE_MEMORY` (default and minimum `4g`) covers Crawlstone, Chrome and document reading together.

| Part | Takes |
|---|---|
| Crawlstone | up to 1 GB under load, 1.5 GB for a moment on a very large page |
| Chrome | 0.35 GB for the first page, 0.1 to 0.3 GB for each further one, more with many frames |
| A PDF or Word file | up to 1 GB, usually under 0.3 GB |

Raise the memory before **Pages at once** (`Crawlstone__Browser__MaxPages`): about 0.5 GB per heavy page. When memory runs out, the
kernel usually ends one page, which fails with "crashed the browser's tab". If it ends Crawlstone itself, jobs go on
after the restart. `docker inspect <crawlstone container> -f '{{.State.OOMKilled}}'` tells.

## Stop and restart

A stop gives running work 30 seconds (`Crawlstone__Shutdown__GracePeriod`), and Docker kills after 45
(`CRAWLSTONE_STOP_SECONDS`). Keep the second at least 15 seconds above the first, or Crawlstone doesn't start. Jobs go
on after the start. Callers see errors for the few seconds of a deployment.

## Upgrades

1. Back up the database. It is the only way back.
2. Deploy. Crawlstone updates its tables while it starts.

New indexes are built before it answers: about 40 seconds for 3 million request log entries. Don't stop it meanwhile.

### Build indexes ahead

To avoid that wait, build them while the old version still runs. In a checkout of the new version on the server:

```bash
docker build -t crawlstone-next .
(umask 077; docker inspect -f '{{range .Config.Env}}{{println .}}{{end}}' <crawlstone container> > crawlstone.env)
docker run --rm --env-file crawlstone.env --network container:<crawlstone container> --entrypoint sh crawlstone-next -c \
  'dotnet Crawlstone.dll db-patch /tmp/patch.sql -d marten://store/ >&2 && cat /tmp/patch.sql' > patch.sql
rm crawlstone.env    # it holds the secrets
grep '^CREATE INDEX' patch.sql | sed 's/^CREATE INDEX/CREATE INDEX CONCURRENTLY/' > indexes.sql
docker exec -i <postgres container> psql -U crawlstone -d crawlstone < indexes.sql
docker exec <postgres container> psql -U crawlstone -d crawlstone -c \
  "select indexrelid::regclass from pg_index where not indisvalid"
```

"No such file" means nothing has to change. The last command must list nothing: drop an index it names and build it
again. An index on a new table or column can't be built ahead.

## New certificate

You only need one if somebody else got hold of the old. Its end date doesn't matter.

1. Back up the database, and make a certificate as in [step 2](#2-the-certificate), in an empty folder.
2. Move today's values to `Crawlstone__DataProtection__PreviousCertificates__0__Pkcs12` and `…__0__Password`, enter the
   new ones as `…__Certificate__…`, and deploy. The log says `The current certificate has taken over the keys of the one
   it replaced`. Nobody is signed out and no secret is lost.
3. Remove `PreviousCertificates` and deploy. Keep the old certificate as long as you keep backups from before.

If you skip step 2, Crawlstone doesn't start and names the certificate it misses by its SHA-1 number. This prints the
number of a file:

```bash
openssl pkcs12 -in crawlstone.p12 -nokeys -passin pass:<password> | openssl x509 -noout -fingerprint -sha1
```

**If the old certificate is gone for good,** set `Crawlstone__DataProtection__LostCertificates__0` to that number
without colons, and leave it set. Everybody signs in again, the local admin with a recovery code if two-factor sign-in
is on. Lost are the search, model and proxy credentials, running jobs with a webhook or their own headers, and the
webhook signing secret. No webhook is sent until you set a new one.

## Backup and restore

Back up the database and, apart from it, the certificate with its password.

```bash
docker exec <postgres container> pg_dump -U crawlstone -Fc crawlstone > crawlstone.dump
docker exec -i <postgres container> pg_restore -l < crawlstone.dump | grep -c 'TABLE DATA'    # above 30
```

Restore while `crawlstone` is stopped, and try it once before you depend on it:

```bash
docker stop -t 45 <crawlstone container>
docker exec -i <postgres container> sh -c \
  'dropdb -U crawlstone --force crawlstone && createdb -U crawlstone crawlstone && pg_restore -U crawlstone -d crawlstone --exit-on-error' < crawlstone.dump
docker start <crawlstone container>
```

Dokploy's volume backups work too, if they stop the container meanwhile.

## What is kept

| What | Until | Setting |
|---|---|---|
| Request log | 30 days | `Crawlstone__Retention__RequestLogDays` |
| Screenshots and PDFs of scrapes; their links need no key | 24 hours | `Crawlstone__Retention__FileHours` |
| Pages and files of a job | 24 hours after its end | `Crawlstone__Jobs__RetentionHours` |
| Cached pages | 7 days | `Crawlstone__Cache__RetentionDays` |
| Audit log | forever | `Crawlstone__Retention__AuditDays` |
| Jobs, without their pages | forever | |

## Troubleshooting

| You see | Do |
|---|---|
| The container restarts again and again | `docker logs <crawlstone container> 2>&1 \| grep -e 'Hosting failed to start' -e 'Unhandled exception' \| tail -1`: mostly a setting |
| A blank page after a deployment | `https://<domain>/_framework/blazor.web.js` must answer 200. If it does, look at the browser's console |
| Sign-in fails, or the provider shows a redirect URI with `http://` | [step 4](#4-traefiks-network) |
| "No access" after signing in | add the person to the required group, then sign in again. If they are in it, check the groups claim ([step 1](#1-the-sign-in)) |
| "Sign-in failed" | the log says why. `invalid_client` is the secret; an issuer error is the authority |
| "Crawlstone can't read a stored secret" | its certificate was given up as lost; enter the secret again |
| Nobody can sign in, or the password is gone | [Locked out](#locked-out) |
| Search answers 503 | the engines block the server's address. Wait, update SearXNG, or enter a key for Brave or Serper |
| A change of `deploy/searxng/settings.yml` does nothing | restart the `searxng` container |
| "The browser did not start" | the log has Chrome's reason; with `Sandbox=on` see [Chrome's sandbox](#chromes-sandbox) |
| Callers get 429 | the key's own limit, or `Crawlstone__Limits__RequestsPerMinute` |
