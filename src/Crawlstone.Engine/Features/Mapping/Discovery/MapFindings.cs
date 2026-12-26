namespace Crawlstone.Engine.Features.Mapping.Discovery;

// What was found in time, in the order of the sitemaps, the start page and the cache
internal sealed record MapFindings(IReadOnlyList<MapLink> Links, IReadOnlyList<string> Warnings);
