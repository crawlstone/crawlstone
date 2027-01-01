---
description: Give the models in Open WebUI web search and page reading through your own Crawlstone.
---

# Open WebUI

Open WebUI searches the web and reads pages through Crawlstone, as it does through Firecrawl. Tried with
Open WebUI 0.14.3.

1. Issue a key on Crawlstone's [API keys](../dashboard/api-keys.md) page.
2. Start Open WebUI with these variables:

```bash
ENABLE_WEB_SEARCH=true
WEB_SEARCH_ENGINE=firecrawl      # finds the pages
WEB_LOADER_ENGINE=firecrawl      # reads them
FIRECRAWL_API_BASE_URL=https://crawlstone.example.com
FIRECRAWL_API_KEY=crawlstone_…
```

If your Open WebUI has run before, set the same in its **Admin Panel** under **Settings**, **Web Search**: what is stored
there wins over the variables.

Then turn on web search in a chat and ask something. The search and the pages it read appear in Crawlstone's
[request log](../dashboard/activity.md).

If nothing is found, the search engines may block your server. Connect
[Brave, Serper or Litescrape](../install/first-steps.md#connect-what-you-need) then.
