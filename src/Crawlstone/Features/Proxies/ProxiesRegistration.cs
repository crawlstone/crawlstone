using Crawlstone.Features.Audit;
using Crawlstone.Features.Proxies.Checking;
using Crawlstone.Features.Proxies.Demo;
using Crawlstone.Features.Proxies.Health;
using Crawlstone.Features.Proxies.Selection;
using Crawlstone.Infrastructure.DemoData;
using JasperFx.Events.Projections;
using Marten;
using Marten.Schema;

namespace Crawlstone.Features.Proxies;

public static class ProxiesRegistration
{
    extension(IServiceCollection services)
    {
        // The feature that fetches brings the `IProxyTester`
        public IServiceCollection AddProxies()
        {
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
