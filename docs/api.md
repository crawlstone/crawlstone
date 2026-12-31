---
description: Call Crawlstone from your apps. How to sign in with a key, what the endpoints do, and what errors look like.
---

# API

Your apps talk to Crawlstone over HTTP, with JSON both ways. There are two APIs over the same engine:

- **The native API** under `/api/v1`, which this section describes.
- **Firecrawl's API** under `/v2`, for apps that were written for Firecrawl. See
  [Switch from Firecrawl](migrate-from-firecrawl.md).

## Your first request

Issue a key on the [API keys](dashboard/api-keys.md) page and send it with every request:

```bash
export CRAWLSTONE_KEY=crawlstone_…

curl https://crawlstone.example.com/api/v1/scrape \
  -H "Authorization: Bearer $CRAWLSTONE_KEY" -H "Content-Type: application/json" \
  -d '{"url": "https://example.com"}'
```

You get the page as markdown, with its metadata and how it was fetched (shortened here):

```json
{
  "finalUrl": "https://example.com/",
  "statusCode": 200,
  "markdown": "This domain is for use in documentation examples without needing permission. …",
  "metadata": { "title": "Example Domain", "language": "en" },
  "fetch": { "rung": "http", "cache": "miss", "durationMs": 271 }
}
```

The native API also takes the key as `X-Api-Key`.

## Endpoints

| Native, under `/api/v1` | Firecrawl, under `/v2` | Does |
|---|---|---|
| [`POST /scrape`](api/scrape.md) | `/scrape` | reads one page |
| [`POST /search`](api/search.md) | `/search` | searches the web, and scrapes the hits if asked |
| [`POST /map`](api/crawl.md#list-a-sites-addresses) | `/map` | lists a site's addresses |
| [`POST /crawls`](api/crawl.md#crawl-a-site) | `/crawl` | reads a whole site as a job |
| [`POST /batches`](api/crawl.md#scrape-a-list) | `/batch/scrape` | reads a list of pages as a job |
| [`GET /jobs/{id}`](api/crawl.md#follow-a-job), `/jobs/{id}/pages` | `GET` on the job | follows a job |
| | [`/parse`](migrate-from-firecrawl.md#send-a-file), `/parse/formats` | reads a file you send |
| `GET /jobs` | | lists the jobs of the key |
| `DELETE /jobs/{id}` | `DELETE` on the job | cancels a job |
| `GET /me` | | tells about the calling key and its limits |

`/openapi/v1.json` describes every field of the native API for tools and code generators. It needs a key too.

The native API refuses an unknown field, so a typo doesn't pass unnoticed. `/v2` ignores it.

## Errors

An error is problem+json. Its `code` never changes, so let your app decide by that one. On `/v2` it has Firecrawl's
shape, `{ success, error, code }`.

| Status | `code` | Means |
|---|---|---|
| 400 | `invalid_request` | A field is wrong or unknown. The answer names it |
| 400 | `blocked_address` | The address is private, or refused in the settings |
| 401 | `unauthorized` | The key is missing, wrong or revoked |
| 403 | `forbidden` | The key may not do this |
| 403 | `robots_denied` | The site's robots.txt forbids the page |
| 404 | `not_found` | There is no such job, or its results are gone |
| 404 | `not_cached` | You asked for a page from the cache alone, and it isn't there |
| 405 | `method_not_allowed` | The address takes another method, such as `POST` |
| 408 | `timeout` | The page took longer than `timeoutMs` |
| 409 | `idempotency_conflict` | The same `X-Idempotency-Key` came with another request |
| 413 | `too_large` | The page, the file or your request is too large |
| 422 | `unprocessable` | The page was fetched, but can't be read |
| 429 | `rate_limited` | The key has used up its requests. `Retry-After` says when to try again |
| 500 | `internal` | Crawlstone made a mistake. Its log has the reason |
| 502 | `dns_failed`, `connection_failed`, `tls_failed` | The site can't be reached |
| 503 | `llm_unavailable`, `search_unavailable` | No language model or search provider answered |
| 503 | `unavailable` | Crawlstone is restarting. Try again in a few seconds |

A page that the site itself answers with 404 or 500 isn't an error. You get the page with its `statusCode`.
