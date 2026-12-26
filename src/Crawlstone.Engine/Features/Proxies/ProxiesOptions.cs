namespace Crawlstone.Engine.Features.Proxies;

/// <summary>
/// The settings of the proxies.
/// </summary>
public sealed class ProxiesOptions
{
    public const string Section = "Crawlstone:Proxies";

    /// <summary>
    /// When pages go through a proxy.
    /// With <see cref="ProxyPolicy.Always"/> a page fails when no proxy works.
    /// </summary>
    public ProxyPolicy Use { get; set; } = ProxyPolicy.Blocked;

    /// <summary>
    /// How many minutes a site keeps the proxy it was last fetched through.
    /// </summary>
    public int StickyMinutes { get; set; } = 30;

    /// <summary>
    /// After how many failures in a row a proxy rests.
    /// </summary>
    public int FailuresToRest { get; set; } = 3;

    /// <summary>
    /// How many minutes a proxy rests at first; each further rest is twice as long, up to two hours.
    /// </summary>
    public int RestMinutes { get; set; } = 10;

    /// <summary>
    /// The page a proxy has to reach to pass its test, empty for no tests.
    /// </summary>
    public string TestUrl { get; set; } = "https://api.ipify.org/";

    /// <summary>
    /// Hosts, or <c>host:port</c>, of proxies that may have a private address.
    /// Every other proxy at a private address stays unused.
    /// </summary>
    public string[] AllowedPrivateHosts { get; set; } = [];

    /// <summary>
    /// The <see cref="TestUrl"/> as an address, <c>null</c> when it is empty.
    /// </summary>
    public Uri? FindTestPage() => TestUrl.Length == 0 ? null : new Uri(TestUrl);
}
