using Crawlstone.Engine.Infrastructure.Callers;

namespace Crawlstone.Engine.Features.Searching;

/// <summary>
/// Searches the web.
/// </summary>
public interface ISearcher
{
    /// <summary>
    /// Searches the web; a failure is a <c>CrawlstoneException</c>.
    /// </summary>
    Task<SearchResult> SearchAsync(SearchRequest request, Caller caller, CancellationToken cancellationToken);
}
