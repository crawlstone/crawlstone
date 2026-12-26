using Crawlstone.Engine.Map.Requests;

namespace Crawlstone.Engine.Firecrawl.Requests;

// Firecrawl's map as Crawlstone's own, and what was lost on the way
internal sealed record MappedMap(MapRequest Request, IReadOnlyList<string> Warnings);
