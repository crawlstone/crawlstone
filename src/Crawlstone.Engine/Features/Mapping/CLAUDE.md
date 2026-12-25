# Traps: maps, sitemaps, a crawl's addresses

- Write addresses through `PageAddress`, compare them through `CrawlAddress` or `MapAddress`. `PageKey.Of` alone keeps
  session ids and the query, so the same page comes twice.
- `SitemapParser` reads through `NodeLimitStream` and `FewNames`, since a few packed kilobytes can hold millions of
  names. A new file format needs the same limits.
- Every address a map keeps asks `AddressShare` for its length first; all maps share one `AddressRoom`.
- A sitemap that can't be read to its end is a gap (`HasGaps`) and becomes a warning. A 404, a 410, or a page in place
  of a file the site never named is not.
