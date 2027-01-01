using System.Collections.Concurrent;
using Crawlstone.Engine.Search.Options;
using Crawlstone.Engine.Search.Providers;
using Crawlstone.Engine.Search.Requests;

namespace Crawlstone.Engine.Tests.Search.Support;

// A provider that answers what the test says, page by page
internal sealed class FakeProvider(SearchProviderKind kind) : ISearchProvider
{
    private readonly ConcurrentQueue<ProviderQuery> _queries = new();

    public SearchProviderKind Kind => kind;

    public bool IsPaid => kind is not SearchProviderKind.SearXng;

    public bool IsConfigured { get; set; } = true;

    public IReadOnlySet<SearchSource> Sources { get; set; } =
        new HashSet<SearchSource> { SearchSource.Web, SearchSource.News, SearchSource.Images };

    public int LastPage { get; set; } = int.MaxValue;

    public Func<ProviderQuery, CancellationToken, Task<ProviderResult>> Answer { get; set; } =
        (_, _) => Task.FromResult(new ProviderResult([]));

    public IReadOnlyList<ProviderQuery> Queries => [.. _queries];

    public bool HasPage(ProviderQuery query) => query.Page <= LastPage;

    public Task<ProviderResult> SearchAsync(ProviderQuery query, CancellationToken cancellationToken)
    {
        _queries.Enqueue(query);
        return Answer(query, cancellationToken);
    }

    public void Finds(params string[] urls) =>
        Answer = (_, _) => Task.FromResult(ResultOf(urls));

    public void FindsAtLocation(params string[] urls) =>
        Answer = (_, _) => Task.FromResult(ResultOf(urls) with { SearchedAtLocation = true });

    public void Fails(SearchFailureReason reason) =>
        Answer = (_, _) => throw new SearchProviderException(reason, $"failed with {reason}");

    public static ProviderResult ResultOf(params string[] urls) =>
        new([.. urls.Select(url => new ProviderHit(url, "Titel"))]);
}
