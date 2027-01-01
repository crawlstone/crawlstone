---
description: Search the web for pages, news and images, and get the hits as markdown in the same request.
---

# Search

`POST /api/v1/search` asks SearXNG, and then Brave, Serper or Litescrape if you [entered their keys](../configuration.md#search).

```bash
curl https://crawlstone.example.com/api/v1/search \
  -H "Authorization: Bearer $CRAWLSTONE_KEY" -H "Content-Type: application/json" \
  -d '{"query": "postgres full text search", "limit": 5}'
```

The hits come back under `web`, `news` and `images`, each with `position`, `url` and `title`. Pages and news
also have a `description`. An image has its own address in `imageUrl`, and `url` is the page it is on. `provider` names
who answered.

## Read the hits too

With `scrape`, every hit is also scraped and has its page under `page`. It takes the options of a
[scrape](scrape.md#options), and `{}` for the defaults:

```bash
curl https://crawlstone.example.com/api/v1/search \
  -H "Authorization: Bearer $CRAWLSTONE_KEY" -H "Content-Type: application/json" \
  -d '{"query": "postgres full text search", "limit": 3, "scrape": {"formats": ["markdown"]}}'
```

Such a search takes no actions, and no `Authorization` or `Cookie` header, since both would go to every site it finds.
Other headers do go out.

## Options

| Field | Default | What it does |
|---|---|---|
| `query` | required | Up to 500 characters |
| `limit` | `10` | The most hits of each source, up to 100 |
| `sources` | `["web"]` | `web`, `news` and `images` |
| `timeRange` | | `day`, `week`, `month`, `year`, or `{"from": "2026-01-01", "to": "2026-01-31"}` |
| `country` | | A two-letter code, such as `at` |
| `language` | | A code such as `de` or `de-AT`. Without one SearXNG prefers English pages, unless its settings name a `default_lang` |
| `includeDomains`, `excludeDomains` | | Up to 20 and up to 500 domains. Subdomains count too |
| `safeSearch` | `false` | Filters adult results |
| `timeoutMs` | `60000` | Time for the search and all its scrapes, up to 300,000 |
| `scrape` | | Scrapes every hit |

If SearXNG finds nothing while only a few of its engines don't answer, the result is empty and has a warning.

If every provider fails, the answer is 503 with `search_unavailable`. That mostly means that the search engines block
your server's address, see [Troubleshooting](../operations.md#troubleshooting).
