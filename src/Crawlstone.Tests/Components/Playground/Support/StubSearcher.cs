using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Search;
using Crawlstone.Engine.Search.Options;
using Crawlstone.Engine.Search.Requests;
using Crawlstone.Engine.Search.Results;

namespace Crawlstone.Tests.Components.Playground.Support;

public sealed class StubSearcher : ISearcher
{
    public List<SearchRequest> Asked { get; } = [];

    public SearchResult Result { get; set; } = new()
    {
        Provider = SearchProviderKind.SearXng
    };

    public Exception? Failure { get; set; }

    public Task<SearchResult> SearchAsync(
        SearchRequest request, Caller caller, CancellationToken cancellationToken)
    {
        lock (Asked) Asked.Add(request);

        return Failure is null
            ? Task.FromResult(Result)
            : Task.FromException<SearchResult>(Failure);
    }
}
