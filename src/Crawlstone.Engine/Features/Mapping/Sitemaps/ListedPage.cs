namespace Crawlstone.Engine.Features.Mapping.Sitemaps;

// A page as a sitemap names it, with the date it gives
internal sealed record ListedPage(Uri Url, DateTimeOffset? LastModified);
