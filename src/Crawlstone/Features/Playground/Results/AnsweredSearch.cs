using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Searching;

namespace Crawlstone.Features.Playground.Results;

/// <summary>A result with the sources that were asked, since those on the page may be others by now.</summary>
public sealed record AnsweredSearch(SearchResult Result, IReadOnlyList<SearchSource> Sources);
