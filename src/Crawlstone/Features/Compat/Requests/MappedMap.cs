using Crawlstone.Features.Mapping;

namespace Crawlstone.Features.Compat.Requests;

/// <summary>Firecrawl's map as Crawlstone's own, and what was lost on the way.</summary>
internal sealed record MappedMap(MapRequest Request, IReadOnlyList<string> Warnings);
