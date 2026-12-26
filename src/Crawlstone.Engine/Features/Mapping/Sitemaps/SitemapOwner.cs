using Crawlstone.Engine.Features.Fetching;

namespace Crawlstone.Engine.Features.Mapping.Sitemaps;

// Whose sitemaps are read: the address a caller named, and how its site is to be asked
internal sealed record SitemapOwner(Uri Url, RequestOptions Options);
