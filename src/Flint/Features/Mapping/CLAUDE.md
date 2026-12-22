# Traps: maps, sitemaps and the addresses of a crawl

- A crawl and a map write addresses through `PageAddress` only, and compare them through `CrawlAddress` or `MapAddress`.
  `PageKey.Of` alone keeps session ids and the query, and the same page would come twice.
- An `XmlReader` keeps every name, the depth and all attributes of an element, and a few packed kilobytes hold millions.
  `SitemapParser` reads through `NodeLimitStream` and `FewNames`; a new form of file needs the same limits.
- Every address a map keeps takes its length from `AddressShare`, and all maps together share one `AddressRoom`: a site
  with addresses of 2,000 characters fills the memory otherwise. Whatever finds more pages for a map asks it first.
- A sitemap that can't be read, or not to its end, is a gap of the `SitemapReading` (`HasGaps`), which a map tells as a
  warning. A 404 or 410 is none, nor is a page in place of a file the site never named: many answer everything with one.
