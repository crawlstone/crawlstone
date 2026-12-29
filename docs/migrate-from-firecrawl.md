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

An app that calls `api.firecrawl.dev/v1` can't switch this way. To go back, restore the two settings.

The .NET SDK worked with all 30 releases from 1.0.0 to 1.17.0 in a run by hand, and the test suite covers the latest.
The JavaScript SDK was tried with 4.61.0 and the Python SDK with 4.63.0: a scrape, a crawl and a map. The Python SDK
doesn't read `FIRECRAWL_API_URL`, so pass `api_url` in the code. The .NET SDK reads it, unless the code passes an
`apiUrl`.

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
- Options of a browser (`actions`, `waitFor`, `location`, `mobile`, `screenshot`) are refused with 400.
- A file can have [50 MB](configuration.md#fetching-pages), and an HTML or text file 20 MB.
- The request log keeps the file's name. With `zeroDataRetention` it keeps neither the name nor the options.

## What behaves differently

- A page can be two days old. Send `"maxAge": 0` for a fresh one.
- `json` and `summary` need a [language model](configuration.md#language-model).
- Pages closed by robots.txt fail with 403.
- Credits count lower: 1 for a search of 10 hits or a whole PDF. A credit budget in your app lets more through.
- The SDK repeats a timeout four times, so a page that takes 60 seconds takes four minutes to fail.
- Job results come in the order they finished. Match them by `metadata.sourceURL`.
- The same job started again within 10 seconds is the first one, even if that has ended.
- Webhook metadata comes back as text, `3` as `"3"`.
- `zeroDataRetention` keeps a page out of the cache, but the request log still has its address.
- Not available: `/v2/extract`, and formats such as `branding` and `changeTracking`.
