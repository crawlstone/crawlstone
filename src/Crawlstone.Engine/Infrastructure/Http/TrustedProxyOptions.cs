namespace Crawlstone.Engine.Infrastructure.Http;

/// <summary>
/// The proxies whose <c>X-Forwarded-For</c> and <c>X-Forwarded-Proto</c> headers Crawlstone believes.
/// While none is named, those are all with a private address, as a proxy in Docker or on the same server has.
/// </summary>
public sealed class TrustedProxyOptions
{
    public const string Section = "Server";

    private static readonly string[] PrivateNetworks =
        ["127.0.0.0/8", "10.0.0.0/8", "172.16.0.0/12", "192.168.0.0/16", "::1/128", "fc00::/7"];

    /// <summary>
    /// Single addresses of trusted proxies, such as <c>10.0.1.7</c>.
    /// </summary>
    public string[] TrustedProxies { get; set; } = [];

    /// <summary>
    /// Ranges of trusted proxies in CIDR notation, such as <c>10.0.1.0/24</c>.
    /// </summary>
    public string[] TrustedNetworks { get; set; } = [];

    /// <summary>
    /// The named networks, or the private ones while nobody is named.
    /// </summary>
    public IEnumerable<string> NetworksInForce() =>
        TrustedProxies.Length == 0 && TrustedNetworks.Length == 0
            ? PrivateNetworks
            : TrustedNetworks;
}
