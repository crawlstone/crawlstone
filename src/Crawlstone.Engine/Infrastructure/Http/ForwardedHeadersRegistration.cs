using System.Net;
using Crawlstone.Engine.Infrastructure.Validation;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using IPNetwork = System.Net.IPNetwork;

namespace Crawlstone.Engine.Infrastructure.Http;

public static class ForwardedHeadersRegistration
{
    // Behind Traefik the browser's scheme and address arrive in headers, which only a trusted proxy may set
    public static IServiceCollection AddCrawlstoneForwardedHeaders(this IServiceCollection services)
    {
        services.AddSingleton<IValidator<TrustedProxyOptions>, TrustedProxyOptionsValidator>();
        services.AddOptionsWithFluentValidation<TrustedProxyOptions>(TrustedProxyOptions.Section);
        services
            .AddOptions<ForwardedHeadersOptions>()
            .Configure<IOptions<TrustedProxyOptions>>(Trust);

        return services;
    }

    // ASP.NET believes every sender while both lists are empty, so without a trusted proxy it reads no header at all
    private static void Trust(ForwardedHeadersOptions options, IOptions<TrustedProxyOptions> trusted)
    {
        var proxies = trusted.Value;

        options.KnownProxies.Clear();
        options.KnownIPNetworks.Clear();
        options.ForwardedHeaders = proxies.TrustsAnyProxy
            ? ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
            : ForwardedHeaders.None;

        foreach (var proxy in proxies.KnownProxies)
        {
            options.KnownProxies.Add(IPAddress.Parse(proxy));
        }

        foreach (var network in proxies.KnownNetworks)
        {
            options.KnownIPNetworks.Add(IPNetwork.Parse(network));
        }
    }
}
