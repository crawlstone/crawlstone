# API

Crawlstone has two APIs over the same engine: its own under `/api/v1`, and Firecrawl's under `/v2`. Both take a key as
`Authorization: Bearer crawlstone_…`; the native one also as `X-Api-Key`.

```bash
curl https://crawlstone.example.com/api/v1/scrape \
  -H "Authorization: Bearer $CRAWLSTONE_KEY" -H "Content-Type: application/json" \
  -d '{"url": "https://example.com", "formats": ["markdown", {"type": "screenshot"}]}'
```

`/openapi/v1.json` describes every field of the native API, and needs a key too.

| Native | Firecrawl | Does |
|---|---|---|
| `POST /scrape` | `/scrape` | reads one page |
| `POST /search` | `/search` | searches, and scrapes the hits if asked |
| `POST /map` | `/map` | lists a site's addresses |
| `POST /crawls` | `/crawl` | starts a crawl |
| `POST /batches` | `/batch/scrape` | starts a batch |
| `GET /jobs/{id}`, `/jobs/{id}/pages` | `GET` on the job | follows a job |
| `DELETE /jobs/{id}` | `DELETE` on the job | cancels it |
| `GET /me` | | tells about the calling key |

Errors are problem+json with a stable `code`, on `/v2` Firecrawl's `{ success, error, code }`. `ErrorCatalog` has them
all.

## What may surprise you

- **A page can be two days old.** Send `"cache": {"maxAgeMs": 0}`, on `/v2` `"maxAge": 0`, for a fresh one. All keys
  share the cache.
- **A site's own 404 is a success** with `statusCode` 404.
- **A slow page may come back unfinished**, with a warning, after half of its time. Raise `timeoutMs`.
- **Main content leaves out** comments, newsletter boxes, consent texts and cards that are mostly links. Send
  `"content": {"mainOnly": false}`, on `/v2` `"onlyMainContent": false`, for everything.
- **A consent page can come back as the page**, with a warning. Crawlstone clicks nothing by itself.
- **`json` and `summary` need a language model** in Settings.
- **`maxDepth` isn't exact.** A page counts with the depth it was first found at.
- **A crawl ignores query parameters** on `/api/v1`, but not on `/v2`. Set `ignoreQueryParameters` to choose.
- **A search that scrapes refuses `Authorization` and `Cookie` headers**, since they would go to every site found.
  Other headers do go out.

## Actions

Actions click, type, press, scroll, wait, run a script or take a picture before the page is read.

- **They run once.** Crawlstone never retries a page after its first action. Chrome itself may resend a request when a
  connection breaks, so don't trigger what must never happen twice.
- **They stay on the site you name.** If the page leaves for another site by itself, the rest is skipped with a warning.
  For a login, request the address of the login page.
- **They follow your own click.** If your click leads to another site, the next action types there, passwords included.
- **Frames of other sites**, such as payment forms, can't be typed into. Request the frame's address.
- **Keep secrets out of selectors.** They show up in errors and in the request log.

## Webhooks

Each event is signed: `X-Crawlstone-Signature: sha256=<HMAC of the body>`, with the secret from Settings. A
receiver that doesn't answer 2xx is tried again after 1, 5 and 15 minutes.

- A cancelled native job sends nothing. On `/v2` every end sends `completed`, as Firecrawl has no other event.
- Page events of a native job carry no content.
- A new signing secret counts at once.
- With `WEBHOOKS_SECRET_PER_KEY=true`, a job that an API key started is signed with that key's own secret: the
  HMAC-SHA256 of the key's id, keyed with the signing secret from Settings, both as UTF-8 text, written as 64 lower-case
  hex digits. Use those digits as text, as you would the signing secret:

  ```bash
  printf %s "$KEY_ID" | openssl dgst -sha256 -hmac "$SIGNING_SECRET"
  ```

  The id is in lower case with hyphens. The dashboard shows it as `key=` in the address of the Jobs page once you filter
  by that key. Give a receiver's owner the result, never the signing secret. Rotating an API key keeps its id and so
  its webhook secret, a new key gets a new one, and a new signing secret changes them all.
- A job started or run again in the dashboard has no key, so the signing secret itself signs its webhooks.

## Switch an app from Firecrawl

An app on the .NET `firecrawl-sdk` needs two settings and no code. All 30 releases from 1.0.0 to 1.17.0 worked in a
run by hand; the test suite covers the latest. Firecrawl's SDKs for other languages are untested. They need the same two
changes, as does an app that calls `/v2` without an SDK.

```bash
FIRECRAWL_API_URL=https://crawlstone.example.com    # without /v2
<the app's own setting for the key>=crawlstone_…
```

The SDK reads the first by itself, unless the code passes an `apiUrl`. An app that calls `api.firecrawl.dev/v1` can't
switch this way. To go back, restore the two settings.

What differs from Firecrawl:

- Pages closed by robots.txt fail with 403.
- Credits count lower: 1 for a search of 10 hits or a whole PDF. A credit budget in your app lets more through.
- The SDK repeats a timeout four times, so a page that takes 60 seconds takes four minutes to fail.
- Job results come in the order they finished. Match them by `metadata.sourceURL`.
- The same job started again within 10 seconds is the first one, even if that has ended.
- Webhook metadata comes back as text, `3` as `"3"`.
- `zeroDataRetention` keeps a page out of the cache, but the request log still has its address.
- Not available: `/v2/parse`, `/v2/extract`, and formats such as `branding` and `changeTracking`.
