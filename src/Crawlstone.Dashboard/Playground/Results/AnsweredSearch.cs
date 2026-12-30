using Crawlstone.Engine.Search.Requests;
using Crawlstone.Engine.Search.Results;

namespace Crawlstone.Dashboard.Playground.Results;

/// <summary>
/// The result of a search and what it asked.
/// </summary>
/// <param name="Result">What the search answered.</param>
/// <param name="Sources">The sources that were asked, since those on the page may be others by now.</param>
public sealed record AnsweredSearch(SearchResult Result, IReadOnlyList<SearchSource> Sources);
