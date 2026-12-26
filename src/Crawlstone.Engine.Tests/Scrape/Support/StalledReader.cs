using Crawlstone.Engine.Content;
using Crawlstone.Engine.Content.Options;
using Crawlstone.Engine.Content.Requests;
using Crawlstone.Engine.Content.Results;
using Crawlstone.Engine.Fetch.Results;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Scrape.Support;

// Reads until nobody waits for it any more, which is soon: a clock it is given has moved on past every limit
public sealed class StalledReader(FakeTimeProvider? clock = null) : IContentReader
{
    private readonly TaskCompletionSource<PageContent> _never = new();

    public Task<PageContent> ReadAsync(
        FetchedPage page, ContentOptions options, ContentNeeds needs, CancellationToken cancellationToken)
    {
        clock?.Advance(TimeSpan.FromHours(1));

        return _never.Task.WaitAsync(cancellationToken);
    }
}
