namespace Crawlstone.Engine.Mapping.Sitemaps;

// A page as a sitemap names it, with the date it gives
internal sealed record ListedPage(Uri Url, DateTimeOffset? LastModified);
