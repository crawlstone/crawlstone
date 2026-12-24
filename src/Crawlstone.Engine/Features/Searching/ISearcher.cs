using Crawlstone.Engine.Infrastructure.Callers;

namespace Crawlstone.Engine.Features.Searching;

public interface ISearcher
{
    /// <summary>Searches the web; a failure is a CrawlstoneException.</summary>
    Task<SearchResult> SearchAsync(SearchRequest request, Caller caller, CancellationToken cancellationToken);
}
