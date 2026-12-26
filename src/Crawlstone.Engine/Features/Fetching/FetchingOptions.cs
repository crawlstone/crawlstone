namespace Crawlstone.Engine.Features.Fetching;

/// <summary>
/// How Crawlstone fetches from sites.
/// </summary>
public sealed class FetchingOptions
{
    public const string Section = "Crawlstone:Fetching";

    /// <summary>
    /// Whether what a site's <c>robots.txt</c> refuses is left alone.
    /// </summary>
    public bool RespectRobots { get; set; } = true;

    /// <summary>
    /// The <c>robots.txt</c> name whose rules Crawlstone follows; without any, those for everyone hold.
    /// </summary>
    public string RobotsAgent { get; set; } = "CrawlstoneBot";

    /// <summary>
    /// The user agent sent to sites, empty for that of Crawlstone's Chrome.
    /// </summary>
    public string UserAgent { get; set; } = "";

    /// <summary>
    /// The <c>Accept-Language</c> header of a request that names no languages.
    /// </summary>
    public string AcceptLanguage { get; set; } = "en-US,en;q=0.9";

    /// <summary>
    /// How many fetches run at one host at the same time.
    /// </summary>
    public int HostConcurrency { get; set; } = 4;

    /// <summary>
    /// The least time between the starts of two fetches at one host, in milliseconds.
    /// </summary>
    public int HostDelayMs { get; set; } = 250;

    /// <summary>
    /// How long a site may take to accept a connection, in seconds.
    /// </summary>
    public int ConnectTimeoutSeconds { get; set; } = 10;

    /// <summary>
    /// The largest a page, a document or a screenshot may be once unpacked, in MB.
    /// </summary>
    public int MaxBodyMegabytes { get; set; } = 50;

    /// <summary>
    /// Hosts, as <c>name</c> or <c>name:port</c>, that may have a private address; all others are refused.
    /// </summary>
    public string[] AllowedPrivateHosts { get; set; } = [];

    /// <summary>
    /// Public addresses or CIDR networks that are refused too, such as this server's own behind a NAT.
    /// </summary>
    public string[] RefusedAddresses { get; set; } = [];

    /// <summary>
    /// For how many hours a host that needed a browser or a proxy starts there, 0 for never.
    /// </summary>
    public int RememberRungHours { get; set; } = 24;
}
