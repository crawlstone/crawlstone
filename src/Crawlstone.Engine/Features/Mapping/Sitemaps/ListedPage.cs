namespace Crawlstone.Engine.Features.Mapping.Sitemaps;

/// <summary>A page as a sitemap names it, with the date it gives.</summary>
internal sealed record ListedPage(Uri Url, DateTimeOffset? LastModified);
