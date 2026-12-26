namespace Crawlstone.Engine.Features.Mapping.Sitemaps;

// A page the sitemaps of a site list, with the key that tells it from others
internal sealed record SitemapPage(
    Uri Url,
    string Key,
    DateTimeOffset? LastModified
);
