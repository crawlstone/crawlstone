using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Fetch.Results;

namespace Crawlstone.Engine.Tests.Scrape.Support;

// Has the page in time, and hands it out only once the time is over
internal sealed class LateFetcher(IPageFetcher real, CancellationToken over) : IPageFetcher
{
    public async Task<FetchOutcome> FetchAsync(FetchRequest request, CancellationToken cancellationToken)
    {
        var outcome = await real.FetchAsync(request, cancellationToken);
        await Task.WhenAny(new TaskCompletionSource().Task.WaitAsync(over));

        return outcome;
    }
}
