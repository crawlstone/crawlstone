using Flint.Features.Activity;
using Flint.Features.ApiKeys;
using Flint.Features.Audit;
using Flint.Features.Compat;
using Flint.Features.Content;
using Flint.Features.Extraction;
using Flint.Features.Fetching;
using Flint.Features.Jobs;
using Flint.Features.Mapping;
using Flint.Features.Playground;
using Flint.Features.Proxies;
using Flint.Features.Scraping;
using Flint.Features.Searching;
using Flint.Features.Settings;
using Flint.Features.Status;

namespace Flint.Features;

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
