---
description: Every setting of Crawlstone with its default, how to set it, and which ones the dashboard can change.
---

# Configuration

You configure Crawlstone with environment variables. With Docker Compose they go into `.env`, and `docker compose up -d`
applies a change. In [Dokploy](install/dokploy.mdx), [Coolify](install/coolify.md) and other tools they go
into the service's environment. Only the database and the encryption key are required, and every guide sets both
up. Everything else has a default that suits a small server.

## How settings work

- **Names.** `BROWSER_MAX_PAGES` sets `MaxPages` in the section `Browser`. .NET's own form `Browser__MaxPages` works too
  and wins over the short one. Log messages name a setting as `Browser:MaxPages`.
- **Lists** take one variable per entry, counted from 0: `SEARCH_ORDER_0`, `SEARCH_ORDER_1`.
- **Mistakes stop the start.** A value out of range or a missing requirement ends Crawlstone right away, and the log
  names the setting.
- **The dashboard wins.** The [Settings page](dashboard/settings.md) edits most of what is below, except lists and what
  Crawlstone needs to start. What you save there applies at once and overrides the variables.
- **Special characters.** Docker Compose changes values with `$`, spaces or `#`. Put such a value in single quotes.
- **The compose file wins over `.env`.** What `compose.yml` lists under `environment` can only be changed there.

## Server

| Variable | Default | What it does |
|---|---|---|
| `DATABASE_CONNECTION_STRING` | required | The Postgres database. The compose file sets it from `POSTGRES_PASSWORD`. Connect directly, not through a pooler in transaction mode. |
| `SERVER_PUBLIC_URL` | | The address people reach Crawlstone at. Webhooks of `/v2` jobs link to screenshots and PDFs there. |
| `SERVER_TRUSTED_NETWORKS_0` | private addresses | The network your reverse proxy connects from, such as `10.0.1.0/24`. By default, Crawlstone believes every proxy with a private address, as in Docker or on the same server. Set it when your proxy has a public address, or to trust nobody else: once you name one, only those you name count. See [Reverse proxy](install/reverse-proxy.md). |
| `SERVER_TRUSTED_PROXIES_0` | | The same for a single address, such as `10.0.1.7`. |
| `SERVER_KILLED_AFTER_SECONDS` | | When your platform kills a stopping container. `compose.yml` sets it from `CRAWLSTONE_STOP_SECONDS`. Elsewhere, set it to the same number as Docker's stop timeout. |
| `SERVER_SHUTDOWN_GRACE_PERIOD` | `00:00:30` | How long running work may take to finish when Crawlstone stops, up to 10 minutes. Keep it 15 seconds below the time after which the container is killed. |

## Docker Compose

These are read by the compose file, not by Crawlstone.

| Variable | Default | What it does |
|---|---|---|
| `POSTGRES_PASSWORD` | required | Counts when the volume is first created. To change it later, change it in Postgres as well. |
| `SEARXNG_SECRET` | required | Any long random text. |
| `CRAWLSTONE_VERSION` | `latest` | The version of the image. |
| `COMPOSE_PROFILES` | | `caddy` also starts Caddy, which gets a certificate and answers on the ports 80 and 443. |
| `CRAWLSTONE_DOMAIN` | `localhost` | The domain that Caddy answers for. |
| `CRAWLSTONE_MEMORY` | `4g` | [Memory](operations.md#memory) for Crawlstone and its Chrome. `4g` is the minimum. |
| `CRAWLSTONE_PORT` | `8080` | The port on `127.0.0.1`. |
| `CRAWLSTONE_STOP_SECONDS` | `45` | When Docker kills a container that is still stopping. Keep it 15 seconds above `SERVER_SHUTDOWN_GRACE_PERIOD`, or Crawlstone doesn't start. |
| `CRAWLSTONE_COMMAND_TIMEOUT` | `30` | Seconds one database command may take, 0 for no limit. |

## Encryption

| Variable | Default | What it does |
|---|---|---|
| `ENCRYPTION_KEY` | required | A random text of at least 32 characters, such as one from `openssl rand -hex 32`. It protects sessions and stored secrets. Keep a copy apart from your database backups. |
| `ENCRYPTION_PREVIOUS_KEYS_0` | | The key you are replacing, for one start. See [New encryption key](operations.md#new-encryption-key). |
| `ENCRYPTION_LOST_KEYS_0` | | The id of a key that is gone for good, as the failed start names it. |
| `ENCRYPTION_CERTIFICATE`, `ENCRYPTION_CERTIFICATE_PASSWORD` | | What older versions used instead of a key. Back up the database, start once with both set, then remove these two. An older version can't read the secrets after that. |
| `ENCRYPTION_PREVIOUS_CERTIFICATES_0_PKCS12`, `ENCRYPTION_PREVIOUS_CERTIFICATES_0_PASSWORD` | | An older certificate that encrypted some secrets, for one start. |
| `ENCRYPTION_LOST_CERTIFICATES_0` | | The SHA-1 number of a certificate that is gone for good. |

## Sign-in

`ADMIN_PASSWORD` makes the local admin at the start, where there is none yet. Without it, the first visitor makes the
admin. Both variables do nothing once there is one.

| Variable | Default | What it does |
|---|---|---|
| `ADMIN_USERNAME` | `admin` | The name of the first admin. |
| `ADMIN_PASSWORD` | | Their password, at least 12 characters. |

Without the following, the local admin is the only one who can sign in. [Sign-in](dashboard/sign-in.md#connect-a-provider) shows
how to connect a provider, which you can also do in the dashboard.

| Variable | Default | What it does |
|---|---|---|
| `OIDC_AUTHORITY` | | The provider's issuer URL, exactly as its discovery document writes it. |
| `OIDC_CLIENT_ID` | | The client ID. |
| `OIDC_CLIENT_SECRET` | | The client secret. |
| `OIDC_REQUIRED_GROUP` | `crawlstone-admins` | Only members of this group get in. |
| `OIDC_GROUPS_CLAIM` | `groups` | The ID token claim that lists the groups. |
| `OIDC_SCOPE` | `openid profile email` | The scopes to ask for, separated by spaces. |
| `OIDC_IGNORE_STORED` | `false` | Ignores the sign-in saved in the dashboard, for when wrong values [lock you out](dashboard/sign-in.md#when-you-are-locked-out). |
| `DEVELOPMENT_SIGN_IN` | `false` | Signs everyone in as a made-up admin while no provider is set. Outside Development, Crawlstone refuses to start with it. |

## Limits

| Variable | Default | What it does |
|---|---|---|
| `LIMITS_REQUESTS_PER_MINUTE` | `300` | Requests per minute for a key without its own limit, up to 100,000. |
| `LIMITS_STATUS_REQUESTS_PER_MINUTE` | `1500` | How often a key may also ask about its jobs, per minute. |
| `LIMITS_CONCURRENT_SCRAPES` | `16` | Scrapes that callers wait for and that run at once, up to 1,000. |
| `LIMITS_QUEUED_SCRAPES` | `200` | How many more wait for their turn, up to 100,000. |

## Fetching pages

| Variable | Default | What it does |
|---|---|---|
| `FETCH_RESPECT_ROBOTS` | `true` | Follows robots.txt, for single pages too. |
| `FETCH_ROBOTS_AGENT` | `CrawlstoneBot` | The name Crawlstone looks for in robots.txt. |
| `FETCH_USER_AGENT` | | The user agent it sends. Empty sends that of its Chrome. |
| `FETCH_ACCEPT_LANGUAGE` | `en-US,en;q=0.9` | The languages it asks for. |
| `FETCH_HOST_CONCURRENCY` | `4` | Fetches at one host at once, 1 to 64. |
| `FETCH_HOST_DELAY_MS` | `250` | Milliseconds between two fetches at one host, up to 60,000. |
| `FETCH_CONNECT_TIMEOUT_SECONDS` | `10` | How long a connection may take to open, 1 to 60. |
| `FETCH_MAX_BODY_MEGABYTES` | `50` | The largest page or file, 1 to 500. A file sent to `/v2/parse` never has more than 50. |
| `FETCH_REMEMBER_RUNG_HOURS` | `24` | How long Crawlstone remembers that a host needs a browser, up to 720. 0 forgets at once. |
| `FETCH_ALLOWED_PRIVATE_HOSTS_0` | | A host in your own network that may be fetched, such as `wiki.internal`. All others are refused. |
| `FETCH_REFUSED_ADDRESSES_0` | | A public address or network that must not be fetched, such as the server's own when Crawlstone runs in a container or behind a NAT. |
| `FETCH_SYSTEM_PROXY` | | A forward proxy, if it is the server's only way out. Empty takes `HTTPS_PROXY`, and `NO_PROXY` is ignored. Close that proxy to your own network, since it resolves the names. |

## Browser

| Variable | Default | What it does |
|---|---|---|
| `BROWSER_ENABLED` | `true` | Loads pages that need it in Chrome. |
| `BROWSER_MAX_PAGES` | `4` | Pages in Chrome at once, 1 to 32. Raise the [memory](operations.md#memory) first. |
| `BROWSER_RECYCLE_AFTER_PAGES` | `100` | Starts a fresh Chrome after this many pages, up to 10,000. |
| `BROWSER_SETTLE_MS` | `500` | How long a page must load nothing new to count as complete, 50 to 10,000. |
| `BROWSER_MAX_SETTLE_MS` | `5000` | How long Crawlstone waits for that at most, 50 to 60,000. |
| `BROWSER_ACTION_TIMEOUT_SECONDS` | `30` | How long one action may take, 1 to 30. |
| `BROWSER_BLOCK_MEDIA` | `true` | Skips video and sound, and also images and fonts when no picture is asked for. |
| `BROWSER_BLOCK_ADS` | `true` | Skips known hosts of ads and tracking. |
| `BROWSER_SANDBOX` | `auto` | `auto`, `on` or `off`, see [Chrome's sandbox](operations.md#chromes-sandbox). |
| `CHROME_PATH` | set by the image | The Chrome to use. Without one, Crawlstone fetches over plain HTTP only. |

## Proxies

You add the proxies themselves [in the dashboard](dashboard/proxies.md).

| Variable | Default | What it does |
|---|---|---|
| `PROXIES_USE` | `blocked` | `blocked` uses a proxy where a site refuses Crawlstone, `always` for every page, `never` for none. |
| `PROXIES_STICKY_MINUTES` | `30` | How long a site keeps the same proxy, up to 1,440. |
| `PROXIES_FAILURES_TO_REST` | `3` | Failures in a row before a proxy rests, 1 to 100. |
| `PROXIES_REST_MINUTES` | `10` | The first rest, 1 to 120. Each further one is twice as long, up to two hours. |
| `PROXIES_TEST_URL` | `https://api.ipify.org/` | The page a proxy must reach to pass its test. That site sees your proxies' addresses. Empty switches the tests off. |
| `PROXIES_ALLOWED_PRIVATE_HOSTS_0` | | A proxy that may have a private address, such as `10.0.0.5:3128`. Close that proxy to your own network, since it resolves the names itself. |

## Content

| Variable | Default | What it does |
|---|---|---|
| `CONTENT_MAX_DOCUMENT_PAGES` | `500` | Pages read of one document, up to 10,000. |
| `CONTENT_MAX_MARKDOWN_MEGABYTES` | `10` | Longer markdown is cut, with a warning. 1 to 100. |
| `CONTENT_PARALLEL_DOCUMENTS` | by memory | Pages, PDFs and Office files read at once: one with `4g`, two with `6g`. Up to 256. |

## Cache

| Variable | Default | What it does |
|---|---|---|
| `CACHE_ENABLED` | `true` | Keeps fetched pages, shared by all keys. |
| `CACHE_DEFAULT_MAX_AGE_HOURS` | `48` | How old a cached page may be when the request doesn't say, up to 8,760. |
| `CACHE_MAX_AGE_DAYS` | `7` | The oldest page a request may ask for, 1 to 365. |
| `CACHE_RETENTION_DAYS` | `7` | How long a page is kept, 1 to 365. |

## Search

Crawlstone asks the providers in order. SearXNG needs no key. Brave and Serper are only asked once you enter theirs.

| Variable | Default | What it does |
|---|---|---|
| `SEARCH_ORDER_0`, `SEARCH_ORDER_1`, `SEARCH_ORDER_2` | `SearXng`, `Brave`, `Serper` | Which providers are asked, and in which order. |
| `SEARCH_SCRAPE_CONCURRENCY` | `5` | Hits of one search scraped at once, 1 to 50. |
| `SEARCH_COOLDOWN_SECONDS` | `300` | How long a provider rests after a rate limit or a refused key, up to a day. |
| `SEARXNG_BASE_URL` | `http://searxng:8080` | Where SearXNG answers. Empty does without it. |
| `BRAVE_API_KEY` | | The key for Brave Search. |
| `SERPER_API_KEY` | | The key for Serper. |

## Language model

The formats `json`, `summary`, `question` and `highlights` need a model. [In the
dashboard](dashboard/settings.md#language-model) you can also test it.

| Variable | Default | What it does |
|---|---|---|
| `LLM_BASE_URL` | | An OpenAI-compatible API, such as `https://api.openai.com/v1`. |
| `LLM_API_KEY` | | Its key, if it needs one. |
| `LLM_MODEL` | | The model's name as the provider writes it. |
| `LLM_MAX_INPUT_TOKENS` | `60000` | How much of a page the model reads, 1,000 to 2,000,000. |
| `LLM_MAX_OUTPUT_TOKENS` | `8000` | How long its answer can be, 100 to 200,000. |
| `LLM_TIMEOUT_SECONDS` | `90` | How long it has for one page, 5 to 300. |
| `LLM_CONCURRENT_PAGES` | `16` | Pages it reads at once, 1 to 256. Jobs get half of them. |
| `LLM_TEMPERATURE` | `0` | 0 to 2. |
| `LLM_STRUCTURED_OUTPUT` | `Auto` | How the provider gets your JSON Schema: `Schema` sends it as a schema, `Json` writes it into the prompt, `Auto` chooses. |

## Jobs and webhooks

| Variable | Default | What it does |
|---|---|---|
| `JOBS_WORKERS` | `8` | Pages of all jobs scraped at once, 1 to 64. |
| `JOBS_DEFAULT_CONCURRENCY` | `5` | Pages of one job at once when its request doesn't say, 1 to 64. |
| `JOBS_MAX_CONCURRENCY` | `20` | The most a request may ask for, 1 to 64. |
| `JOBS_MAX_PAGES_PER_CRAWL` | `10000` | The largest crawl, up to 10,000 pages. |
| `JOBS_RETENTION_HOURS` | `24` | How long a job's pages are kept after its end, up to 8,760. |
| `WEBHOOKS_SIGNING_SECRET` | made at the first start | Signs webhooks, 16 characters or more. Set it before the first start: once Crawlstone has made its own or you [rotate it in the dashboard](dashboard/settings.md#webhooks), this one doesn't count. |
| `WEBHOOKS_ALLOW_HTTP` | `true` | Lets webhooks go to plain http. A receiver in your own network also needs its host in `FETCH_ALLOWED_PRIVATE_HOSTS_0`. |
| `WEBHOOKS_SECRET_PER_KEY` | `false` | Signs the webhooks of a job that an API key started with [a secret of that key](api/webhooks.md#a-secret-for-each-key), so the owner of one receiver can't forge webhooks to another's. Turning it on or off changes what those receivers must check with, at once. |

## What is kept

| Variable | Default | What it does |
|---|---|---|
| `RETENTION_REQUEST_LOG_DAYS` | `30` | Days in the request log, 1 to 3,650. |
| `RETENTION_FILE_HOURS` | `24` | Hours that screenshots and PDFs of scrapes stay, 1 to 8,760. Their links need no key. |
| `RETENTION_AUDIT_DAYS` | `0` | Days in the audit log. 0 keeps it forever. |

Jobs themselves stay in the list forever, without their pages.

## Logs and telemetry

| Variable | Default | What it does |
|---|---|---|
| `OTEL_EXPORTER_OTLP_ENDPOINT` | | Where traces, metrics and logs go, such as `http://localhost:4317`. Empty sends nothing. |
| `OTEL_EXPORTER_OTLP_PROTOCOL` | `grpc` | `grpc`, or `http/protobuf` for port 4318. |
| `OTEL_EXPORTER_OTLP_HEADERS` | | Headers for the collector: `name=value,name=value`. |
| `OTEL_SERVICE_NAME` | `crawlstone` | The name Crawlstone reports. |
| `OTEL_RESOURCE_ATTRIBUTES` | | Further attributes it reports. |
| `Logging__LogLevel__Default` | `Information` | The lowest level that is logged. `Logging__LogLevel__Marten` sets it for Marten alone, for example. |

## Related

- [Self-hosting](self-hosting.md): the ways to install Crawlstone.
- [Settings](dashboard/settings.md): what you can change while Crawlstone runs.
