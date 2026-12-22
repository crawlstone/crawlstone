using Flint.Features.Searching;

namespace Flint.Features.Compat.Requests;

/// <summary>Firecrawl's search as Flint's own, and what the answer needs beyond it.</summary>
internal sealed record MappedSearch(
    SearchRequest Request,
    IReadOnlyList<CompatCategory> Categories,
    bool SortsByDate,
    IReadOnlyList<string> Warnings);
