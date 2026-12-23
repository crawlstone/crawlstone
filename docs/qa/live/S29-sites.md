# Public sites through Crawlstone, third look, 2026-12-23

From slice S29: `main` at `115e9ed4`, Chrome 159, native scrape (`markdown`, `links`, `cache.maxAgeMs` 0), three at once, from a cloud VM behind a proxy. `Text` is characters of Markdown.

| Address | Status | Rung | Seconds | Text | What came |
|---|---|---|---|---|---|
| https://www.golem.de/ | 200 | http | 3.1 | 2801 | the consent page, and the warning says so |
| https://www.derstandard.at/ | 200 | browser | 7.0 | 381 | the consent page ("your device does not allow the options"), and the warning says so |
| https://excalidraw.com/ | 200 | browser | 5.5 | 438 | the app's words |
| https://hn.algolia.com/?q=dotnet | 200 |  | 9.1 | 16275 | results |
| https://nextjs.org/docs/app/getting-started | 200 |  | 0.7 | 10804 | the article |
| https://www.gnu.org/philosophy/free-sw.html | 403 |  | 5.2 |  | `robots_denied`: no answer within 5 s; `curl` gets none from this VM either |
| https://docs.python.org/3/tutorial/classes.html | 200 |  | 0.5 | 39776 | the chapter |
| https://developer.mozilla.org/en-US/docs/Web/HTTP/Guides/Overview | 200 |  | 0.5 | 20529 | the article |
| https://arxiv.org/abs/1706.03762 | 200 |  | 0.5 | 7963 | the abstract page |
| https://arxiv.org/pdf/1706.03762 (PDF) | 200 | http | 17.1 | 40562 | the paper; 15 s of it the download |
| https://www.gov.uk/browse/business | 200 |  | 1.0 | 4243 | the links |
| https://www.irs.gov/pub/irs-pdf/f1040.pdf (PDF) | 200 |  | 2.1 | 9660 | the form |
| https://calibre-ebook.com/downloads/demos/demo.docx (Word) | 200 |  | 1.4 | 10323 | the document |
| https://www.openstreetmap.org/about | 200 |  | 1.1 | 2923 | the page |
| https://www.lenzing.com/ | 200 | browser | 24.2 | 10872 | whole now (M6 gave 2,867); HTTP said "Parts of the page are left for its script to write" |
| https://www.wko.at/ | 200 |  | 1.1 | 9422 | the page |
| https://crates.io/crates/serde | 200 |  | 3.0 | 4043 | the crate's page |
| https://demo.playwright.dev/todomvc/ | 200 | http | 0.4 | 223 | the page's few words |
| https://stripe.com/at/pricing | 200 |  | 0.8 | 20198 | prices |
| https://www.bbc.com/news | 200 |  | 0.5 | 18116 | headlines |

An empty rung: not written down in that run.

## The rest of the flow

| What | Sites | Came |
|---|---|---|
| Search, native | three queries: plain, with scraped pages, news | 200, results; SearXNG |
| Map, native and SDK | docs.python.org/3/tutorial | 200, addresses with titles |
| Crawl, native | books.toscrape.com, limit 6 | completed, 6 of 6 |
| Batch, native | example.com, quotes.toscrape.com/js, rfc2324.txt | completed, 3 of 3 |
| `/v2` with `firecrawl-sdk` 1.17.0 | scrape (script-built, PDF, Word), map, search, crawl (quotes.toscrape.com, 4), batch, credits, concurrency | all answered, both jobs completed |
| Playground | react.dev/learn | the article, fetched directly |
| Built image | quotes.toscrape.com/js, excalidraw.com, react.dev with screenshot, a PDF, a Word file, search | read; excalidraw came empty with a warning in 2 of 3 tries |
