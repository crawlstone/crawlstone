using Crawlstone.Engine.Activity;
using Crawlstone.Engine.ApiKeys;
using Crawlstone.Engine.Audit;
using Crawlstone.Engine.Compat;
using Crawlstone.Engine.Content;
using Crawlstone.Engine.Extraction;
using Crawlstone.Engine.Fetching;
using Crawlstone.Engine.Jobs;
using Crawlstone.Engine.Mapping;
using Crawlstone.Engine.Proxies;
using Crawlstone.Engine.Scraping;
using Crawlstone.Engine.Searching;
using Crawlstone.Engine.Settings;
using Crawlstone.Engine.Status;

namespace Crawlstone.Engine;

// Every feature of the Engine, in the order of their dependencies: a lower one never names a higher one
public static class FeatureRegistration
{
    public static IServiceCollection AddFeatures(this IServiceCollection services) =>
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

    // What a feature maps itself; Wolverine finds the other endpoints
    public static WebApplication MapFeatures(this WebApplication app) => app.MapCompat();
}
