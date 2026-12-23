using Crawlstone.Infrastructure.Callers;

namespace Crawlstone.Features.Searching;

public interface ISearcher
{
    /// <summary>Searches the web; a failure is a CrawlstoneException.</summary>
    Task<SearchResult> SearchAsync(SearchRequest request, Caller caller, CancellationToken cancellationToken);
}
