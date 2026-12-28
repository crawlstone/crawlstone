---
description: Read a whole site or a list of pages as a job, follow it, and list a site's addresses without reading them.
---

# Crawl, batch and map

A crawl follows the links of a site, and a batch reads a list you already have. Both can take minutes or hours, so they
run as jobs: you start one, get its id, and collect the pages. A map only lists a site's addresses and answers at once.

## Crawl a site

```bash
curl https://crawlstone.example.com/api/v1/crawls \
  -H "Authorization: Bearer $CRAWLSTONE_KEY" -H "Content-Type: application/json" \
  -d '{"url": "https://example.com/docs/", "limit": 50, "excludePaths": ["/docs/archive/"]}'
```

It answers 202 with the job:

```json
{ "id": "01a2be69-9f54-7818-b097-abe8ee7ba7d1", "kind": "crawl", "status": "running", "url": "https://example.com/docs/" }
```

By default a crawl stays below its start address. So `https://example.com/docs/` doesn't lead to
`https://example.com/blog/`.

| Field | Default | What it does |
|---|---|---|
| `url` | required | Where the crawl starts |
| `limit` | `1000` | The most pages, up to 10,000 |
| `maxDepth` | | How many links away from the start. A page counts with the depth it was first found at |
| `includePaths`, `excludePaths` | | Regular expressions for the path. An address must match one of the first and none of the second |
| `matchFullUrl` | `false` | Matches them against the whole address instead |
| `sitemap` | `include` | `include` also uses the site's sitemaps, `skip` ignores them, `only` follows nothing else |
| `entireDomain` | `false` | Also takes pages that aren't below the start address |
| `subdomains` | `false` | Also takes subdomains |
| `externalLinks` | `false` | Also takes linked pages of other sites |
| `ignoreQueryParameters` | `true` | Counts addresses that differ only in their query as one page |
| `delayMs` | | Rests between two pages, and reads one at a time |
| `concurrency` | `5` | Pages at once, up to 20 |
| `scrape` | | How each page is read, with the options of a [scrape](scrape.md#options) |
| `webhook` | | Where to [report](webhooks.md) |

## Scrape a list

```bash
curl https://crawlstone.example.com/api/v1/batches \
  -H "Authorization: Bearer $CRAWLSTONE_KEY" -H "Content-Type: application/json" \
  -d '{"urls": ["https://example.com/", "https://example.com/about"], "scrape": {"formats": ["markdown"]}}'
```

It takes up to 10,000 `urls`, and `concurrency`, `scrape` and `webhook` as a crawl does. One wrong address refuses the
batch. With `"ignoreInvalidUrls": true` it is left out instead, and the answer lists it under `invalidUrls`.

## Follow a job

```bash
curl https://crawlstone.example.com/api/v1/jobs/$JOB -H "Authorization: Bearer $CRAWLSTONE_KEY"
```

`status` is `running`, `completed`, `failed` or `cancelled`. `total`, `completed` and `failed` count the pages. Instead
of asking again and again, let a [webhook](webhooks.md) tell you.

Then get the pages, with what was scraped:

```bash
curl "https://crawlstone.example.com/api/v1/jobs/$JOB/pages?include=content&limit=20" \
  -H "Authorization: Bearer $CRAWLSTONE_KEY"
```

| Parameter | What it does |
|---|---|
| `include=content` | Adds what was scraped. Without it you get only addresses and states |
| `state` | Only pages in one state, such as `completed` or `failed` |
| `limit` | Pages per answer, 1 to 200. The default is 50 |
| `after` | The next part of the list. Send the `next` of the last answer |

The pages are under `items`. At the end of the list, `next` is missing. With `state=completed` you can read along while the job runs, because new pages
only come at the end.

The pages stay for 24 hours after the job has ended, or as long as
[`JOBS_RETENTION_HOURS`](../configuration.md#jobs-and-webhooks) says.

To cancel a job, send `DELETE` to `/api/v1/jobs/$JOB`. The pages it has already read stay.

## Start a job only once

If your app sends a request again after a lost connection, it could start the same job twice. Send an
`X-Idempotency-Key` of your own with the request: for a day, the same key gets the same job.

## List a site's addresses

```bash
curl https://crawlstone.example.com/api/v1/map \
  -H "Authorization: Bearer $CRAWLSTONE_KEY" -H "Content-Type: application/json" \
  -d '{"url": "https://example.com", "search": "pricing", "limit": 100}'
```

It reads the sitemaps and the start page, and answers with `links`: the address of each page, and its title and date
where they are known. `search` puts the pages that fit first and leaves none out.

| Field | Default | What it does |
|---|---|---|
| `limit` | `5000` | The most addresses, up to 100,000 |
| `sitemap` | `include` | `include`, `skip` or `only` |
| `includeSubdomains` | `true` | Also lists subdomains |
| `ignoreQueryParameters` | `true` | Lists addresses that differ only in their query once |
| `useCache` | `true` | Also uses stored sitemaps and pages that were scraped lately |
| `timeoutMs` | `60000` | What is found by then is returned |
