---
description: Read pages, search the web and crawl sites in n8n with your own Crawlstone, through n8n's Firecrawl node.
---

# n8n

n8n's Firecrawl node works with Crawlstone. Tried with n8n 3.7.9 and version 2.2.0 of the node.

1. In a workflow, select **+**, search for **Firecrawl** and install the node. Only an owner of the n8n instance can.
2. Issue a key on Crawlstone's [API keys](../dashboard/api-keys.md) page.
3. Add the node, and in its credential set:

| Field | Value |
|---|---|
| Base URL | `https://crawlstone.example.com/v2`, with the `/v2` |
| API Key | the key |

n8n tests the credential when you save it.

## What works

| Operation | Note |
|---|---|
| Scrape, search, map | The result comes at once |
| Crawl, batch scrape | You get an `id`. Pass it to the operation that gets the status, after a **Wait** node |
| Credit usage | Counts pages. Crawlstone has no limit on them |
| Agent, browser, interact, extract | Not available. See [what behaves differently](../migrate-from-firecrawl.md#what-behaves-differently) |

The formats `json` and `summary` need a [language model](../configuration.md#language-model).
