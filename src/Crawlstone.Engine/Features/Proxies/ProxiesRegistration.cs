using Crawlstone.Engine.Features.Audit;
using Crawlstone.Engine.Features.Proxies.Checking;
using Crawlstone.Engine.Features.Proxies.Demo;
using Crawlstone.Engine.Features.Proxies.Health;
using Crawlstone.Engine.Features.Proxies.Selection;
using Crawlstone.Engine.Infrastructure.DemoData;
using Crawlstone.Engine.Infrastructure.Validation;
using FluentValidation;
using JasperFx.Events.Projections;
using Marten;
using Marten.Schema;

namespace Crawlstone.Engine.Features.Proxies;

public static class ProxiesRegistration
{
    /// <summary>
    /// Adds the proxies.
    /// The feature that fetches brings the <c>IProxyTester</c>.
    /// </summary>
    public static IServiceCollection AddProxies(this IServiceCollection services)
    {
        services.AddSingleton<IValidator<ProxiesOptions>, ProxiesOptionsValidator>();
        services.AddOptionsWithFluentValidation<ProxiesOptions>(ProxiesOptions.Section);

        services.AddSingleton<ProxyPool>();
        services.AddSingleton<ProxyChecks>();
        services.AddSingleton<ProxyStorage>();
        services.AddSingleton<ProxySecrets>();
        services.AddSingleton<ProxyCatalog>();
        services.AddSingleton<ProxyActivity>();
        services.AddSingleton<ProxySelector>();
        services.AddSingleton<ProxyHealthLog>();
        services.AddSingleton<ProxyHealthWriter>();
        services.AddSingleton<ProxyHealthStorage>();
        services.AddSingleton<ProxyTestability>();
        services.AddSingleton<ProxyAdministration>();
        services.AddSingleton<IProxyAdministration>(
            provider => provider.GetRequiredService<ProxyAdministration>());
        services.AddHostedService(provider => provider.GetRequiredService<ProxyHealthWriter>());
        services.AddSingleton<ProxyCheckWorker>();
        services.AddHostedService(provider => provider.GetRequiredService<ProxyCheckWorker>());
        services.AddAuditSource<ProxiesAuditSource>();
        services.AddDemoData<ProxiesDemoData>();
        services.ConfigureMarten(Configure);

        return services;
    }

    private static void Configure(StoreOptions options)
    {
        options.Projections.Add(new ProxyProjection(), ProjectionLifecycle.Inline);
        options.Schema.For<ProxyEndpoint>().UniqueIndex(UniqueIndexType.Computed, proxy => proxy.Key);
        options.Schema
            .For<ProxyHealth>()
            .Index(health => health.RestUntil!)
            .Index(health => health.TestDueAt!);
        options.Schema
            .For<ProxyHostRest>()
            .Index(rest => rest.Host)
            .Index(rest => rest.Until);
    }
}
