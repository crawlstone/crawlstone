# Public sites through Crawlstone, 2026-12-22

From slice S29A: `main` at `1c0610c`, Chrome 158, native scrape with `markdown` and `links`, no cache read, six at once, from a cloud VM
behind a proxy. `Text` is characters of markdown. What a site answers changes by the hour; the findings are in `ledger/reports/S29A.md`.

| Address | Status | Rung | Seconds | Text | Attempts, or the error |
|---|---|---|---|---|---|
| https://www.rfc-editor.org/rfc/rfc9309.html | 200 | http | 0.7 | 35727 | http ok 200 |
| https://www.gnu.org/licenses/gpl-3.0.html | | | 5.1 | | 403 `robots_denied`: robots.txt did not answer within 5 seconds, so the page may not be fetched |
| https://motherfuckingwebsite.com/ | 200 | http | 0.6 | 3347 | http ok 200 |
| https://danluu.com/ | 200 | http | 0.6 | 17568 | http ok 200 |
| https://lite.cnn.com/ | | | 0.8 | | 403 `robots_denied`: The robots.txt of lite.cnn.com asks CrawlstoneBot not to fetch this page |
| https://news.ycombinator.com/ | 200 | http | 0.7 | 12953 | http ok 200 |
| https://www.bbc.com/news | 200 | http | 0.5 | 15877 | http ok 200 |
| https://orf.at/ | 200 | http | 1.5 | 37861 | http ok 200 |
| https://www.derstandard.at/ | 200 | browser | 4.3 | 381 | http empty 200(Most of the page's text is in its script) browser ok 200 |
| https://www.theguardian.com/international | 200 | http | 0.6 | 70491 | http ok 200 |
| https://www.spiegel.de/ | 200 | http | 1.7 | 55810 | http ok 200 |
| https://www.lemonde.fr/ | 200 | http | 0.9 | 14988 | http ok 200 |
| https://en.wikipedia.org/wiki/Web_scraping | 200 | http | 0.6 | 57184 | http ok 200 |
| https://de.wikipedia.org/wiki/Wien | 200 | http | 2.3 | 429109 | http ok 200 |
| https://ja.wikipedia.org/wiki/東京 | 200 | browser | 4.9 | 95466 | http blocked 429(The site answered 429) http blocked 429(The site answered 429) browser ok 200 |
| https://html.spec.whatwg.org/ | | | 4.0 | | 413 `too_large`: The page holds more than 600000 elements, texts and comments. |
| https://en.wikipedia.org/wiki/List_of_Unicode_characters | 200 | http | 4.2 | 690489 | http ok 200 |
| https://www.ecma-international.org/publications-and-standard | 200 | http | 4.2 | 4880 | http ok 200 |
| https://developer.mozilla.org/en-US/docs/Web/HTTP/Status | 200 | http | 0.7 | 25384 | http ok 200 |
| https://learn.microsoft.com/en-us/dotnet/csharp/ | 200 | http | 0.4 | 9964 | http ok 200 |
| https://react.dev/learn | 200 | http | 0.4 | 14943 | http ok 200 |
| https://docs.python.org/3/library/asyncio.html | 200 | http | 0.2 | 5344 | http ok 200 |
| https://www.postgresql.org/docs/current/sql-select.html | 200 | http | 1.1 | 65951 | http ok 200 |
| https://angular.dev/overview | 200 | http | 0.4 | 8370 | http ok 200 |
| https://github.com/JasperFx/marten | 200 | http | 1.1 | 27807 | http ok 200 |
| https://raw.githubusercontent.com/JasperFx/marten/master/REA | 200 | http | 0.4 | 16957 | http ok 200 |
| https://www.nuget.org/packages/Marten | 200 | http | 0.4 | 12574 | http ok 200 |
| https://registry.npmjs.org/left-pad | 200 | http | 0.3 | 22588 | http ok 200 |
| https://quotes.toscrape.com/js/ | 200 | browser | 2.4 | 1526 | http empty 200(Most of the page's text is in its script) browser ok 200 |
| https://todomvc.com/examples/react/dist/ | 200 | browser | 1.9 | 651 | http empty 200(The page is filled by its script) browser ok 200 |
| https://excalidraw.com/ | 200 | browser | 2.6 | 438 | http empty 200(The page is filled by its script) browser ok 200 |
| https://bsky.app/ | 200 | browser | 2.0 | 0 | http empty 200(The page is filled by its script) browser ok 200 |
| https://squoosh.app/ | 200 | browser | 3.2 | 734 | http empty 200(Most of the page's text is in its script) browser ok 200 |
| https://demo.playwright.dev/todomvc/ | 200 | http | 0.4 | 223 | http ok 200 |
| https://github.com/JasperFx/marten/releases/latest | 200 | http | 0.7 | 8184 | http ok 200 |
| https://httpbin.org/redirect/3 | 200 | http | 1.5 | 829 | http ok 200 |
| https://google.com/ | 200 | browser | 2.6 | 630 | http empty 200(Most of the page's text is in its script) browser ok 200 |
| https://t.co/ | | | 0.2 | | 403 `robots_denied`: The robots.txt of t.co asks CrawlstoneBot not to fetch this page |
| https://httpbin.org/delay/8 | 200 | http | 8.4 | 892 | http ok 200 |
| https://httpbin.org/drip?duration=6&numbytes=100&delay=1 | 200 | http | 7.6 | 101 | http ok 200 |
| https://www.zeit.de/index | | | 0.3 | | 403 `robots_denied`: The robots.txt of www.zeit.de asks CrawlstoneBot not to fetch this page |
| https://www.bild.de/ | 200 | http | 1.2 | 72528 | http ok 200 |
| https://www.ikea.com/at/de/ | 200 | http | 4.0 | 38691 | http ok 200 |
| https://www.amazon.de/ | 200 | http | 1.2 | 372 | http ok 200 |
| https://geizhals.at/ | 200 | browser | 3.8 | 25909 | http blocked 403(Challenge by Cloudflare) browser ok 200 |
| https://www.reddit.com/r/dotnet/ | | | 0.2 | | 403 `robots_denied`: The robots.txt of www.reddit.com asks CrawlstoneBot not to fetch this page |
| https://www.indeed.com/ | 403 | browser | 2.2 | 345 | http blocked 401(Refused by Cloudflare) browser blocked 403(Challenge by Cloudflare) |
| https://www.g2.com/ | 403 | browser | 4.0 | 0 | http blocked 403(Refused by Cloudflare) browser blocked 403(Refused by Cloudflare) |
| https://stackoverflow.com/questions/11227809 | 403 | browser | 1.9 | 0 | http blocked 403(Challenge by Cloudflare) browser blocked 403(Challenge by Cloudflare) |
| https://nowsecure.nl/ | 200 | http | 1.5 | 61 | http ok 200 |
| https://www.linkedin.com/company/microsoft | | | 0.4 | | 403 `robots_denied`: The robots.txt of www.linkedin.com asks CrawlstoneBot not to fetch this page |
| https://weboost.at/ | | | 0.9 | | 502 `tls_failed`: No secure connection to weboost.at: its certificate or TLS setup was refused |
| https://www.wko.at/ | 200 | http | 1.0 | 9244 | http ok 200 |
| https://www.herold.at/ | 200 | http | 1.2 | 1933 | http ok 200 |
| https://www.stripe.com/ | 200 | http | 1.3 | 12408 | http ok 200 |
| https://www.gv.at/ | | | 0.4 | | 502 `connection_failed`: The proxy opened no connection to www.gv.at (status 502) |
| https://www.oesterreich.gv.at/ | 200 | http | 1.5 | 3166 | http ok 200 |
| https://httpbin.org/status/404 | 404 | http | 0.0 | 0 | http ok 404 |
| https://httpbin.org/status/503 | 503 | http | 0.3 | 0 | http ok 503 |
| https://github.com/this-does-not-exist-s29a | 404 | http | 0.7 | 4402 | http ok 404 |
| https://expired.badssl.com/ | | | 0.5 | | 502 `tls_failed`: No secure connection to expired.badssl.com: its certificate or TLS setup was refused |
| https://self-signed.badssl.com/ | | | 1.6 | | 502 `tls_failed`: No secure connection to self-signed.badssl.com: its certificate or TLS setup was refused |
| https://nonexistent-s29a.example/ | | | 0.4 | | 502 `connection_failed`: The proxy opened no connection to nonexistent-s29a.example (status 502) |
| https://httpbin.org/json | 200 | http | 0.0 | 441 | http ok 200 |
| https://httpbin.org/xml | 200 | http | 0.3 | 534 | http ok 200 |
| https://www.w3.org/TR/PNG/iso_8859-1.txt | 404 | http | 0.4 | 565 | http ok 404 |
| https://hnrss.org/frontpage | 200 | http | 0.4 | 15563 | http ok 200 |
| https://httpbin.org/image/png | | | 0.2 | | 422 `unprocessable`: The address answers with image/png, which is neither a page nor a document |
| https://xkcd.com/ | 200 | http | 0.4 | 3051 | http ok 200 |
| https://www.aljazeera.net/ | 200 | http | 0.6 | 45805 | http ok 200 |
| https://www.sueddeutsche.de/ | 200 | http | 0.9 | 44162 | http ok 200 |
| https://www.kernel.org/ | 200 | http | 0.4 | 6869 | http ok 200 |
| https://hn.algolia.com/ | 200 | browser | 2.4 | 19351 | http empty 200(The page is filled by its script) browser ok 200 |
| https://crates.io/crates/serde | 200 | browser | 2.7 | 2506 | http empty 200(The page is filled by its script) browser ok 200 |
| https://www.npmjs.com/package/react | 403 | browser | 2.5 | 257 | http blocked 403(Challenge by Cloudflare) browser blocked 403(Challenge by Cloudflare) |
| https://caniuse.com/ | 200 | http | 0.7 | 4001 | http ok 200 |
| https://regex101.com/ | 200 | http | 0.7 | 1247 | http ok 200 |
| https://rxjs.dev/guide/overview | 200 | browser | 2.8 | 5155 | http empty 200(The page is filled by its script) browser ok 200 |
| https://pub.dev/packages/http | 200 | http | 0.3 | 18450 | http ok 200 |
| https://earthquake.usgs.gov/earthquakes/map/ | 200 | browser | 5.1 | 857 | http empty 200(The page is filled by its script) browser ok 200 |
| https://play.tailwindcss.com/ | 200 | browser | 4.1 | 1270 | http empty 200(The page is filled by its script) browser ok 200 |
| https://app.element.io/ | 200 | browser | 7.2 | 437 | http empty 200(The page is filled by its script) browser ok 200 |
| https://web.telegram.org/k/ | 200 | browser | 8.3 | 184 | http empty 200(The page is filled by its script) browser ok 200 |
| https://lichess.org/ | 200 | browser | 5.0 | 7618 | http blocked 403(Challenge by Cloudflare) browser ok 200 |
| https://www.willhaben.at/iad | 200 | http | 0.6 | 4466 | http ok 200 |
| https://www.karriere.at/jobs/softwareentwickler | 200 | http | 1.3 | 15461 | http ok 200 |
| https://www.oebb.at/ | 200 | http | 1.2 | 12756 | http ok 200 |
| https://www.wienerlinien.at/ | 200 | http | 2.3 | 15173 | http ok 200 |
| https://www.tirol.at/ | 200 | http | 1.9 | 11528 | http ok 200 |
| https://www.heise.de/ | 200 | http | 1.3 | 40015 | http ok 200 |
| https://www.golem.de/ | 200 | http | 1.2 | 2090 | http ok 200 |
| https://www.t-online.de/ | 200 | http | 0.7 | 94475 | http ok 200 |
| https://www.krone.at/ | 200 | http | 1.7 | 80281 | http ok 200 |
| https://www.hofer.at/ | 200 | http | 1.9 | 10099 | http ok 200 |
| https://www.spar.at/ | 200 | browser | 3.8 | 75942 | http blocked 403(Challenge by Cloudflare) browser ok 200 |
| https://www.zalando.at/ | 200 | http | 1.3 | 0 | http ok 200 |
| https://www.booking.com/ | 200 | browser | 4.2 | 28270 | http empty 202(The page is filled by its script) browser ok 200 |
| https://www.airbnb.com/ | 200 | http | 1.3 | 709 | http ok 200 |
| https://www.nytimes.com/ | 403 | browser | 3.9 | 0 | http blocked 403(Refused by DataDome) browser blocked 403(Refused by DataDome) |
| https://medium.com/ | 403 | browser | 2.7 | 526 | http blocked 403(Refused by Cloudflare) browser blocked 403(Refused by Cloudflare) |
| https://www.tripadvisor.com/ | 403 | browser | 5.0 | 0 | http blocked 403(Refused by DataDome) browser blocked 403(Refused by DataDome) |
| https://www.youtube.com/watch?v=jNQXAC9IVRw | 200 | browser | 6.5 | 4516 | http empty 200(The page is filled by its script) browser ok 200 |
| https://x.com/jack/status/20 | | | 0.4 | | 403 `robots_denied`: The robots.txt of x.com asks CrawlstoneBot not to fetch this page |
| https://www.instagram.com/instagram/ | | | 0.3 | | 403 `robots_denied`: The robots.txt of www.instagram.com asks CrawlstoneBot not to fetch this page |
| https://nextjs.org/docs | 200 | http | 0.6 | 3888 | http ok 200 |
| https://vercel.com/ | 200 | http | 0.5 | 2504 | http ok 200 |
| https://www.shopify.com/ | 200 | http | 0.6 | 8395 | http ok 200 |
| https://www.notion.com/ | 200 | http | 0.5 | 4160 | http ok 200 |
| https://linear.app/ | 200 | http | 0.7 | 4212 | http ok 200 |
| https://www.nike.com/at/ | 200 | http | 2.3 | 2185 | http ok 200 |
| https://www.ticketmaster.at/ | 403 | browser | 2.7 | 880 | http blocked 403(The site answered 403) browser blocked 403(The site answered 403) |
| https://www.target.com/ | 200 | http | 0.9 | 8157 | http ok 200 |
| https://www.walmart.com/ | 200 | http | 0.9 | 4744 | http ok 200 |
| https://www.doctolib.de/ | 403 | browser | 3.0 | 220 | http blocked 403(Challenge by Cloudflare) browser blocked 403(Challenge by Cloudflare) |
| https://www.immobilienscout24.at/ | 200 | http | 0.9 | 18248 | http ok 200 |
| https://www.trustpilot.com/review/www.amazon.de | | | 0.3 | | 403 `robots_denied`: The robots.txt of www.trustpilot.com asks CrawlstoneBot not to fetch this page |
| https://www.producthunt.com/ | 403 | browser | 2.3 | 275 | http blocked 403(Challenge by Cloudflare) browser blocked 403(Challenge by Cloudflare) |
| https://www.kleinanzeigen.de/ | 200 | http | 1.0 | 13879 | http ok 200 |
| https://chocolatey.org/ | 200 | http | 0.4 | 11146 | http ok 200 |
| https://openai.com/ | 403 | browser | 4.3 | 59 | http blocked 403(Challenge by Cloudflare) browser blocked 403(Challenge by Cloudflare) |
| https://www.trivago.at/ | 200 | http | 1.1 | 34203 | http ok 200 |
| https://www.hornbach.at/ | 200 | http | 0.6 | 210 | http ok 200 |
| https://discord.com/ | 200 | http | 0.4 | 5943 | http ok 200 |
| https://www.otto.de/ | 200 | http | 0.9 | 2742 | http ok 200 |
| https://www.lieferando.at/ | 403 | browser | 2.7 | 269 | http blocked 403(Challenge by Cloudflare) browser blocked 403(Challenge by Cloudflare) |
| https://www.dm.at/ | 200 | browser | 6.2 | 94107 | http empty 200(The page is filled by its script) browser ok 200 |
