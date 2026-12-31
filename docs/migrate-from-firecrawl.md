---
description: Point an app that was written for Firecrawl at your Crawlstone, and see what behaves differently.
---

# Switch from Firecrawl

Crawlstone answers Firecrawl's API under `/v2`. Most apps only need another address and another key.

## Change two settings

1. Issue a key on the [API keys](dashboard/api-keys.md) page.
2. Give your app the address of your Crawlstone, without `/v2`, and the key:

| Your app uses | Set |
|---|---|
| Firecrawl's .NET SDK | `FIRECRAWL_API_URL=https://crawlstone.example.com`, and your app's own setting for the key |
| Firecrawl's JavaScript SDK | `new Firecrawl({ apiKey, apiUrl: "https://crawlstone.example.com" })` |
| Firecrawl's Python SDK | `Firecrawl(api_key=key, api_url="https://crawlstone.example.com")` |
| No SDK | `https://crawlstone.example.com/v2/…` in place of `https://api.firecrawl.dev/v2/…` |

There are guides for [n8n](connect/n8n.md), [Open WebUI](connect/open-webui.md) and [Hermes](connect/hermes.md).
An app that calls `api.firecrawl.dev/v1` can't switch this way. To go back, restore the two settings.

The .NET SDK worked with all 30 releases from 1.0.0 to 1.17.0 in a run by hand, and the test suite covers the latest.
Every method of the JavaScript SDK 4.61.0 and the Python SDK 4.63.0 was tried, and so were searches, scrapes, maps and
crawls of `firecrawl-mcp` 3.47.0 and `firecrawl-cli` 1.32.0. The Python SDK doesn't read `FIRECRAWL_API_URL`, so pass
`api_url` in the code. The .NET SDK reads it, unless the code passes an `apiUrl`.

## Send a file

`/v2/parse` and the `parse` method of the SDKs, the MCP server and the CLI read a file you send:

```bash
curl https://crawlstone.example.com/v2/parse \
  -H "Authorization: Bearer $CRAWLSTONE_KEY" \
  -F "file=@report.pdf" -F 'options={"formats": ["markdown", "links"]}'
```

- It reads PDF, DOCX, XLSX, PPTX, HTML, CSV, text, Markdown, JSON and XML, as `GET /v2/parse/formats` lists. Any other
  file fails with 422 and `UNSUPPORTED_FILE_TYPE`. Text in images and scans is not read.
- A CSV file comes back as it is, not as a table.
- Nothing a file links to is fetched, and relative links stay as they are written.
- It takes the formats of a scrape. Options of a browser (`actions`, `waitFor`, `location`, `mobile`, `screenshot`)
  are refused with 400.
- A file can have [50 MB](configuration.md#fetching-pages), and an HTML or text file 20 MB.
- The files of one key that are on their way or wait can have 1 GB together, and those of all keys 2 GB. Past that the
  answer is 429.
- The request log keeps the file's name. With `zeroDataRetention` it keeps neither the name nor the options.

## What behaves differently

- A page can be two days old. Send `"maxAge": 0` for a fresh one.
- `json`, `summary`, `question`, `highlights` and the `prompt` of a crawl need a
  [language model](configuration.md#language-model). Without one a crawl with a `prompt` is refused.
- Pages closed by robots.txt fail with 403.
- Credits count lower: 1 for a search of 10 hits or a whole PDF. A credit budget in your app lets more through.
- Past usage is counted from the request log, so it ends where the log does (`RETENTION_REQUEST_LOG_DAYS`).
- Feedback is accepted and dropped.
- The SDK repeats a timeout four times, so a page that takes 60 seconds takes four minutes to fail.
- `watcher()` of the SDKs works over a WebSocket. A key can have 10 open at once, any more ask again and again instead.
  The JavaScript SDK sends its key in the header `Sec-WebSocket-Protocol`, and the answer repeats it, so
  don't let your proxy log that header of either.
- The start page of a crawl is among its results, also when `includePaths` doesn't match it.
- `includePaths` and `excludePaths` take 100 patterns each, with up to 1,000 characters per pattern.
- Job results come in the order they finished. Match them by `metadata.sourceURL`.
- The same job started again within 10 seconds is the first one, even if that has ended.
- Webhook metadata comes back as text, `3` as `"3"` and `true` as `"true"`, without entries that are `null`.
- `zeroDataRetention` keeps a page out of the cache, but the request log still has its address. So it is with
  `lockdown`, which a crawl refuses.
- A search has the sources `web`, `news` and `images` and the categories `github`, `pdf` and `research`. Others beside
  them are left out with a warning.
- A search has no country unless you send one, and a hit comes with the engine's short text, not passages of the page.
- `search` in a map puts the pages that fit first and leaves none out.
- Not available: agents, browser sessions, monitors, Firecrawl's own indexes, and formats such as
  `branding` and `changeTracking`. The refusal says what to use instead.
- `/v1` and `/v2/extract` answer 410, as at Firecrawl.
