namespace Crawlstone.Engine.Infrastructure.Http;

/// <summary>
/// The proxies whose <c>X-Forwarded-For</c> and <c>X-Forwarded-Proto</c> headers Crawlstone believes.
/// </summary>
public sealed class TrustedProxyOptions
{
    public const string Section = "Crawlstone:ForwardedHeaders";

    /// <summary>
    /// Single addresses of trusted proxies, such as <c>10.0.1.7</c>.
    /// </summary>
    public string[] KnownProxies { get; set; } = [];

    /// <summary>
    /// Ranges of trusted proxies in CIDR notation, such as <c>10.0.1.0/24</c>.
    /// </summary>
    public string[] KnownNetworks { get; set; } = [];

    /// <summary>
    /// Whether any proxy or network is named.
    /// </summary>
    public bool TrustsAnyProxy => KnownProxies.Length > 0 || KnownNetworks.Length > 0;
}
