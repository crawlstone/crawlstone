using System.Net;

namespace Crawlstone.Engine.Infrastructure.Http;

// The proxies whose X-Forwarded-For and X-Forwarded-Proto Crawlstone believes, Traefik's network in production
public sealed class TrustedProxyOptions
{
    public const string Section = "Crawlstone:ForwardedHeaders";

    // Single addresses, such as 10.0.1.7
    public string[] KnownProxies { get; set; } = [];

    // Ranges in CIDR notation, such as 10.0.1.0/24
    public string[] KnownNetworks { get; set; } = [];

    public bool TrustsAnyProxy => KnownProxies.Length > 0 || KnownNetworks.Length > 0;

    public bool HasValidProxies => KnownProxies.All(proxy => IPAddress.TryParse(proxy, out _));

    public bool HasValidNetworks => KnownNetworks.All(network => IPNetwork.TryParse(network, out _));

    // A network of everybody would let any caller claim any address, and https where there is none
    public bool TrustsEveryone =>
        KnownNetworks.Any(network => IPNetwork.TryParse(network, out var range) && range.PrefixLength == 0);
}
