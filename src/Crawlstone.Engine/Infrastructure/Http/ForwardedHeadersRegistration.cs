using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using IPNetwork = System.Net.IPNetwork;

namespace Crawlstone.Engine.Infrastructure.Http;

public static class ForwardedHeadersRegistration
{
    private const string InvalidProxies =
        $"{TrustedProxyOptions.Section}:{nameof(TrustedProxyOptions.KnownProxies)} holds an entry that is no address";

    private const string InvalidNetworks =
        $"{TrustedProxyOptions.Section}:{nameof(TrustedProxyOptions.KnownNetworks)} holds an entry that is no network "
        + "in CIDR notation, such as 10.0.1.0/24";

    private const string OpenNetworks =
        $"{TrustedProxyOptions.Section}:{nameof(TrustedProxyOptions.KnownNetworks)} holds a network of every address, "
        + "so anyone could claim to be someone else. Name the proxy's own, such as 10.0.1.0/24";

    extension(IServiceCollection services)
    {
        // Behind Traefik the browser's scheme and address arrive in headers, which only a trusted proxy may set
        public IServiceCollection AddCrawlstoneForwardedHeaders(IConfiguration configuration)
        {
            services
                .AddOptions<TrustedProxyOptions>()
                .Bind(configuration.GetSection(TrustedProxyOptions.Section))
                .Validate(proxies => proxies.HasValidProxies, InvalidProxies)
                .Validate(proxies => proxies.HasValidNetworks, InvalidNetworks)
                .Validate(proxies => !proxies.TrustsEveryone, OpenNetworks)
                .ValidateOnStart();

            services
                .AddOptions<ForwardedHeadersOptions>()
                .Configure<IOptions<TrustedProxyOptions>>(Trust);

            return services;
        }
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
