namespace Crawlstone.Engine.Infrastructure.Http;

/// <summary>
/// The proxies whose <c>X-Forwarded-For</c> and <c>X-Forwarded-Proto</c> headers Crawlstone believes.
/// </summary>
public sealed class TrustedProxyOptions
{
    public const string Section = "Server";

    /// <summary>
    /// Single addresses of trusted proxies, such as <c>10.0.1.7</c>.
    /// </summary>
    public string[] TrustedProxies { get; set; } = [];

    /// <summary>
    /// Ranges of trusted proxies in CIDR notation, such as <c>10.0.1.0/24</c>.
    /// </summary>
    public string[] TrustedNetworks { get; set; } = [];

    /// <summary>
    /// Whether any proxy or network is named.
    /// </summary>
    public bool TrustsAnyProxy => TrustedProxies.Length > 0 || TrustedNetworks.Length > 0;
}
