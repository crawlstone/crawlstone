using Crawlstone.Engine.ApiKeys.Demo;
using Crawlstone.Engine.ApiKeys.Events;
using Crawlstone.Engine.ApiKeys.Limits;
using Crawlstone.Engine.ApiKeys.Projections;
using Crawlstone.Engine.ApiKeys.Secrets;
using Crawlstone.Engine.ApiKeys.Usage;
using Crawlstone.Engine.Audit;
using Crawlstone.Engine.Infrastructure.DemoData;
using Crawlstone.Engine.Infrastructure.Options;
using Crawlstone.Engine.Infrastructure.Security.Authentication;
using Crawlstone.Engine.Infrastructure.Settings;
using JasperFx.Events.Projections;
using Marten;
using Marten.Schema;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.RateLimiting;

namespace Crawlstone.Engine.ApiKeys;

public static class ApiKeysConfiguration
{
    /// <summary>
    /// Adds the keys, the authentication scheme that reads them and the limits.
    /// </summary>
    // HttpConfiguration has the middleware
    public static IServiceCollection AddApiKeys(this IServiceCollection services)
    {
        services.AddOptionsWithFluentValidation<LimitsOptions>(LimitsOptions.Section);
        services.AddEditableSection<LimitsOptions>(LimitsSection.Editable);

        services.AddSingleton<ScrapeSlots>();
        services.AddSingleton<ApiKeyStorage>();
        services.AddSingleton<RequestLimiter>();
        services.AddSingleton<ApiKeyUsageLog>();
        services.AddSingleton<ApiKeyAdministration>();
        services.AddHostedService<ApiKeyUsageWriter>();
        services.AddAuditSource<ApiKeysAuditSource>();
        services.AddDemoData<ApiKeysDemoData>();
        services.ConfigureMarten(Configure);

        services
            .AddAuthentication()
            .AddScheme<AuthenticationSchemeOptions, ApiKeyAuthenticationHandler>(
                AuthenticationSchemes.ApiKey, configureOptions: null);

        services
            .AddRateLimiter(_ => { })
            .AddOptions<RateLimiterOptions>()
            .Configure<RequestLimiter>(RequestLimiting.Configure);

        return services;
    }

    private static void Configure(StoreOptions options)
    {
        options.Projections.Add(new ApiKeyProjection(), ProjectionLifecycle.Inline);
        options.Schema.For<ApiKeyUsage>();
        options.Schema
            .For<ApiKey>()
            .UniqueIndex(UniqueIndexType.Computed, key => key.Hash)
            .Index(key => key.PreviousHash!)
            .Index(key => key.Name, ConfigureNameIndex);
    }

    // A revoked key gives its name back
    private static void ConfigureNameIndex(ComputedIndex index)
    {
        index.Name = ApiKeyStorage.NameIndex;
        index.IsUnique = true;
        index.Casing = ComputedIndex.Casings.Lower;
        index.Predicate = "(data ->> 'RevokedAt') is null";
    }
}
