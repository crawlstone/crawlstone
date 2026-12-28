using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Search.Requests;
using Crawlstone.Engine.Search.Results;

namespace Crawlstone.Engine.Search;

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
