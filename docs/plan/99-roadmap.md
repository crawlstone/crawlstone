# 99 Roadmap

What v1 leaves out, and what its design leaves ready. If one of these turns out almost free once v1 stands, the
orchestrator may add it and records that in `ledger/decisions.md`.

| Feature | Why later | What v1 leaves ready | What it needs |
|---|---|---|---|
| Change monitors | deferred by the brief | cached pages keep the fetched body with a time; jobs, durable scheduling and webhooks exist | `Monitor` stream with a schedule, a page history beyond the cache's expiry, a diff on markdown, format `changeTracking` |
| Agent | deferred by the brief | `Scraper`, `Searcher` and `SiteMapper` are plain services and map one to one onto Typeshift tools; LLM settings exist | a Typeshift agent and toolset, a token budget, async routes `/v2/agent` |
| Interact, browser sandbox | deferred by the brief | the browser pool hands out leases with a deadline; the action model is shared; the gateway holds the network rules | long-lived leases, a session store, a script sandbox |
| Multi-tenancy, credits, billing | deferred by the brief | records carry the key; limits resolve per key | tenants as Marten tenancy, metering |
| Compat v1 (`/v1/*`) | no .NET SDK release calls it | the facade is shapes only | a second set of shapes: flat search array, string links in map, `jsonOptions` |
| `/v2/extract` | removed from Firecrawl's cloud | the `json` format and batch jobs | a job kind that merges answers over several pages |
| `/v2/parse` (upload) | the brief asks for web-hosted documents | the document parsers take a stream | a multipart route, if the document slice did not add it already |
| Further formats: `branding`, `attributes`, `highlights`, `question`, `emails` | not in the brief | formats are records with a converter and a producer each | one producer per format |
| Crawl from a prompt | not in the brief | crawl options are one record; LLM access exists | a schema for the options and one call |
| OCR for scanned PDFs | a heavy dependency | the parser reports pages without text | Tesseract or a vision model behind one interface |
| More document types (XLSX, PPTX, ODT, EPUB) | not in the brief | `IDocumentParser` picked by content type and magic bytes | one parser each |
| Second instance | one host carries the load | jobs run on durable messages and a database lock; settings reload on demand | host limits, rate limits, single flight, cancellation and live feed out of process (Postgres `LISTEN/NOTIFY` or Redis); settings reload across nodes; Wolverine `Balanced` |
| Object storage | Postgres is enough at this size | `IBlobStore` | an S3 implementation |
| Partitioned request log | volume unknown | one table, one writer, one sweep | Marten rolling partitions |
| Roles in the dashboard | one kind of user | policies sit in one place | a second group and a policy per page |
| Webhook for monitors, digest mails | follows from monitors | delivery with retries | |

## Known limits

- One instance: rate limits and host limits count in the process and reset at a restart.
- Search quality follows SearXNG's engines and what they allow from the server's address until a paid key is set.
- Protected sites stay out of reach without good proxies. Crawlstone reports the block and does not fight it.
- **Content:** sliders whose headlines stand in `li > a > figure` can be lost; a shop's menu can stay on a page with
  little text; numbers of paragraphs can appear twice (seen on ris.bka.gv.at); PDF tables without rules stay text.
- **Loading:** a half-written Next.js page whose data are strings within strings would pass as whole. A `defer` script
  that never comes holds a page for half of the time. A page that leaves in the moment it is read can carry the status
  of the one before. A page that comes home late from another site can have too little time for a long `wait` (408).
- **Refresh:** a page whose own code always reloads it at once is visited seven times a scrape, carries a warning and is
  never cached. A `Refresh` header of 1 s or more isn't waited for.
  Behind a click whose script fetches before it navigates, the five visits aren't counted anew.
- **Memory:** a page whose tab the kernel ends for memory fails and is not tried again, in a job neither.
- **Live sites:** excalidraw.com came back empty with a warning in 2 of 3 tries in the image; golem.de and
  derstandard.at give their consent page with a warning.
- **Actions:** Chrome can send a form or a script's `fetch` POST again when a connection breaks. A timeout names no
  attempts.
- **Map and search:** titles of a map are the first link's text, cached pages give none. A hit's `9/1/2025` reads as
  September 1st.
- **Jobs:** the job's page counts the pages read without actions but does not list them; each page's sheet says it.
  Scrolling back in a crawl of over 2,000 pages reads small parts. After Crawlstone was frozen for 100 s, pages can be
  fetched a second time; the job ends right.
- **Dashboard:** warnings of the playground name settings without a link; options of a request cut at 4,096 characters
  stay on one line; "Next try" is empty beside an event that waits for a secret, and words about a secret can be up to
  a minute old; a toast on Jobs is 54 Tabs away; enabling, disabling or removing a proxy asks for no version. On a
  slow line a saved setting takes the focus back from a button of its own row, and on API keys the "Issue key" dialog
  opened by Ctrl+K needs Escape twice (from 400 ms).
- **API:** a chunked body refused with a 407 is read for 10 s at most when the client never ends it.
