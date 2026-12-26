using Crawlstone.Engine.Search;

namespace Crawlstone.Engine.Firecrawl.Requests;

// Firecrawl's search as Crawlstone's own, and what the answer needs beyond it
internal sealed record MappedSearch(
    SearchRequest Request,
    IReadOnlyList<CompatCategory> Categories,
    bool SortsByDate,
    IReadOnlyList<string> Warnings);
