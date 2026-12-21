using Flint.Features.Content;
using Flint.Features.Fetching;

namespace Flint.Tests.Features.Scraping.Support;

// Reads until nobody waits for it any more
public sealed class StalledReader : IContentReader
{
    private readonly TaskCompletionSource<PageContent> _never = new();

    public Task<PageContent> ReadAsync(
        FetchedPage page, ContentOptions options, ContentNeeds needs, CancellationToken cancellationToken) =>
        _never.Task.WaitAsync(cancellationToken);
}
