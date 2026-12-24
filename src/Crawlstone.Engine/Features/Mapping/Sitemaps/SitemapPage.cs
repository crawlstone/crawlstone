namespace Crawlstone.Engine.Features.Mapping.Sitemaps;

/// <summary>A page the sitemaps of a site list, with the key that tells it from others.</summary>
internal sealed record SitemapPage(
    Uri Url,
    string Key,
    DateTimeOffset? LastModified
);
