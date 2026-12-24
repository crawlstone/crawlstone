using Crawlstone.Engine.Features.Fetching;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Features.Fetching.Support;

public static class FetcherExtensions
{
    extension(IServiceCollection services)
    {
        // The limit of a fetch passes on the time of the test. The scrape around it keeps its own, on real time
        public IServiceCollection AddFetcherOn(TimeProvider time) =>
            services.AddSingleton<IPageFetcher>(provider =>
                ActivatorUtilities.CreateInstance<PageFetcher>(provider, new NetworkClock(time)));
    }
}
