using Crawlstone.Engine.Map.Results;

namespace Crawlstone.Engine.Map.Discovery;

// What was found in time, in the order of the sitemaps, the start page and the cache
internal sealed record MapFindings(IReadOnlyList<MapLink> Links, IReadOnlyList<string> Warnings, bool? SitemapFound);
