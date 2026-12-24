using Crawlstone.Engine.Features.Activity;
using Crawlstone.Engine.Features.ApiKeys;
using Crawlstone.Engine.Features.Audit;
using Crawlstone.Engine.Features.Compat;
using Crawlstone.Engine.Features.Content;
using Crawlstone.Engine.Features.Extraction;
using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Jobs;
using Crawlstone.Engine.Features.Mapping;
using Crawlstone.Engine.Features.Proxies;
using Crawlstone.Engine.Features.Scraping;
using Crawlstone.Engine.Features.Searching;
using Crawlstone.Engine.Features.Settings;
using Crawlstone.Engine.Features.Status;

namespace Crawlstone.Engine.Features;

// Every feature of the Engine, in the order of their dependencies: a lower one never names a higher one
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
                .AddCompat();
    }

    extension(WebApplication app)
    {
        // What a feature maps itself; Wolverine finds the other endpoints
        public WebApplication MapFeatures() => app.MapCompat();
    }
}
