namespace Crawlstone.Engine.Features.Proxies;

public sealed class ProxiesOptions
{
    public const string Section = "Crawlstone:Proxies";

    // Blocked: only where a site refuses Crawlstone or can't be reached. Always: a page fails when no proxy works
    public ProxyPolicy Use { get; set; } = ProxyPolicy.Blocked;

    // How long a site keeps the proxy it was last fetched through, in minutes
    public int StickyMinutes { get; set; } = 30;

    // After how many failures in a row a proxy rests
    public int FailuresToRest { get; set; } = 3;

    // How long a proxy rests at first; each further rest is twice as long, up to two hours, in minutes
    public int RestMinutes { get; set; } = 10;

    // What a proxy has to reach to pass its test. Empty for no tests.
    public string TestUrl { get; set; } = "https://api.ipify.org/";

    // Hosts, or host:port, of proxies that may have a private address. Every other proxy at one stays unused.
    public string[] AllowedPrivateHosts { get; set; } = [];

    public Uri? FindTestPage() => TestUrl.Length == 0 ? null : new Uri(TestUrl);
}
