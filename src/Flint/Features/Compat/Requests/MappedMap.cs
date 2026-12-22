using Flint.Features.Mapping;

namespace Flint.Features.Compat.Requests;

/// <summary>Firecrawl's map as Flint's own, and what was lost on the way.</summary>
internal sealed record MappedMap(MapRequest Request, IReadOnlyList<string> Warnings);
