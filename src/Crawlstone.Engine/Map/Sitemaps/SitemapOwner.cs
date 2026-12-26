using Crawlstone.Engine.Fetch.Requests;

namespace Crawlstone.Engine.Map.Sitemaps;

// Whose sitemaps are read: the address a caller named, and how its site is to be asked
internal sealed record SitemapOwner(Uri Url, RequestOptions Options);
