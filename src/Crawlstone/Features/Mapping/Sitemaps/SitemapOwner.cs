using Crawlstone.Features.Fetching;

namespace Crawlstone.Features.Mapping.Sitemaps;

/// <summary>Whose sitemaps are read: the address a caller named, and how its site is to be asked.</summary>
internal sealed record SitemapOwner(Uri Url, RequestOptions Options);
