using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Ladder;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Fetch.Support;

public static class FetcherExtensions
{
    // The limit of a fetch passes on the time of the test. The scrape around it keeps its own, on real time
    public static IServiceCollection AddFetcherOn(this IServiceCollection services, TimeProvider time) =>
        services.AddSingleton<IPageFetcher>(provider =>
            ActivatorUtilities.CreateInstance<PageFetcher>(provider, new NetworkClock(time)));
}
