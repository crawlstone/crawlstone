using Flint.Infrastructure.Callers;

namespace Flint.Features.Searching;

public interface ISearcher
{
    /// <summary>Searches the web; a failure is a FlintException.</summary>
    Task<SearchResult> SearchAsync(SearchRequest request, Caller caller, CancellationToken cancellationToken);
}
