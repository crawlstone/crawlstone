using Crawlstone.Engine.Infrastructure.DemoData;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Proxies.Storage;
using Crawlstone.Engine.Proxies.ValueObjects;

namespace Crawlstone.Engine.Proxies.Demo;

// A handful of made-up proxies for the dashboard; none of their names resolves
internal sealed class ProxiesDemoData(ProxyAdministration proxies) : IDemoData
{
    private static readonly Caller Seeder = new(CallerKind.User, null, "Demo data");

    private static readonly IReadOnlyList<(ProxyScheme Scheme, string Host, string Country, string Name)> Demo =
    [
        (ProxyScheme.Http, "vienna.proxy.example", "AT", "Vienna"),
        (ProxyScheme.Https, "frankfurt.proxy.example", "DE", "Frankfurt"),
        (ProxyScheme.Socks5, "zurich.proxy.example", "CH", "Zurich"),
        (ProxyScheme.Http, "milan.proxy.example", "IT", "Milan")
    ];

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        if ((await proxies.ListAsync(cancellationToken)).Count > 0) return;

        foreach (var (scheme, host, country, name) in Demo)
        {
            var proxy = new ProxyDetails(scheme, host, 8080)
            {
                Country = country,
                Label = name
            };

            var id = await proxies.AddAsync(proxy, Seeder, cancellationToken);
            if (name == "Milan") await proxies.DisableAsync(id, Seeder, cancellationToken);
        }
    }
}
