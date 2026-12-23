using Crawlstone.Features.Searching;

namespace Crawlstone.Features.Compat.Requests;

/// <summary>Firecrawl's search as Crawlstone's own, and what the answer needs beyond it.</summary>
internal sealed record MappedSearch(
    SearchRequest Request,
    IReadOnlyList<CompatCategory> Categories,
    bool SortsByDate,
    IReadOnlyList<string> Warnings);
