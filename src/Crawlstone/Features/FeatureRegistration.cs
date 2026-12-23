using Crawlstone.Features.Activity;
using Crawlstone.Features.ApiKeys;
using Crawlstone.Features.Audit;
using Crawlstone.Features.Compat;
using Crawlstone.Features.Content;
using Crawlstone.Features.Extraction;
using Crawlstone.Features.Fetching;
using Crawlstone.Features.Jobs;
using Crawlstone.Features.Mapping;
using Crawlstone.Features.Playground;
using Crawlstone.Features.Proxies;
using Crawlstone.Features.Scraping;
using Crawlstone.Features.Searching;
using Crawlstone.Features.Settings;
using Crawlstone.Features.Status;

namespace Crawlstone.Features;

// Every feature of the app, in the order of their dependencies: a lower one never names a higher one
public static class FeatureRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddFeatures() =>
            services
                .AddStatus()
                .AddSettings()
                .AddAudit()
                .AddApiKeys()
                .AddProxies()
                .AddFetching()
                .AddActivity()
                .AddContent()
                .AddExtraction()
                .AddScraping()
                .AddSearching()
                .AddMapping()
                .AddJobs()
                .AddCompat()
                .AddPlayground();
    }

    extension(WebApplication app)
    {
        // What a feature maps itself; Wolverine finds the other endpoints
        public WebApplication MapFeatures() => app.MapCompat();
    }
}
