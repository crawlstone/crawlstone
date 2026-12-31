---
description: Let Hermes Agent search the web and read pages through your own Crawlstone instead of Firecrawl.
---

# Hermes Agent

Hermes uses Crawlstone for its tools `web_search` and `web_extract`, as it does a self-hosted Firecrawl. Tried with
Hermes 1.0.6.

1. Issue a key on Crawlstone's [API keys](../dashboard/api-keys.md) page.
2. Add to `~/.hermes/.env`:

```bash
FIRECRAWL_API_URL=https://crawlstone.example.com
FIRECRAWL_API_KEY=crawlstone_…
```

3. Choose it in `~/.hermes/config.yaml`:

```yaml
web:
  backend: firecrawl
```

Restart Hermes and ask it to read a page. The request appears in Crawlstone's [request log](../dashboard/activity.md).
Hermes needs the key: without one Crawlstone answers 401, unlike a self-hosted Firecrawl.

Hermes can also drive Firecrawl's cloud browsers. Crawlstone has none, so choose another browser there.
