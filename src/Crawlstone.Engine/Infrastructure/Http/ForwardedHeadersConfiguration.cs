using System.Net;
using Crawlstone.Engine.Infrastructure.Options;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using IPNetwork = System.Net.IPNetwork;

namespace Crawlstone.Engine.Infrastructure.Http;

public static class ForwardedHeadersConfiguration
{
    // Behind Traefik the browser's scheme and address arrive in headers, which only a trusted proxy may set
    public static IServiceCollection AddCrawlstoneForwardedHeaders(this IServiceCollection services)
    {
        services.AddOptionsWithFluentValidation<TrustedProxyOptions>(TrustedProxyOptions.Section);
        services
            .AddOptions<ForwardedHeadersOptions>()
            .Configure<IOptions<TrustedProxyOptions>>(Trust);

        return services;
    }

    private static void Trust(ForwardedHeadersOptions options, IOptions<TrustedProxyOptions> trusted)
    {
        var proxies = trusted.Value;

        options.KnownProxies.Clear();
        options.KnownIPNetworks.Clear();
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

        foreach (var proxy in proxies.TrustedProxies)
        {
            options.KnownProxies.Add(IPAddress.Parse(proxy));
        }

        foreach (var network in proxies.NetworksInForce())
        {
            options.KnownIPNetworks.Add(IPNetwork.Parse(network));
        }
    }
}
