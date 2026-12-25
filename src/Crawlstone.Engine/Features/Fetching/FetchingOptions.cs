namespace Crawlstone.Engine.Features.Fetching;

public sealed class FetchingOptions
{
    public const string Section = "Crawlstone:Fetching";

    // Leaves alone what a site's robots.txt asks Crawlstone not to fetch
    public bool RespectRobots { get; set; } = true;

    // The name whose rules Crawlstone follows; without any, those for everyone hold
    public string RobotsAgent { get; set; } = "CrawlstoneBot";

    // What Crawlstone calls itself to a site. Empty for that of its Chrome.
    public string UserAgent { get; set; } = "";

    // The Accept-Language header of a request that names no languages
    public string AcceptLanguage { get; set; } = "en-US,en;q=0.9";

    // How many fetches run at one host at the same time
    public int HostConcurrency { get; set; } = 4;

    // How far apart two fetches at one host start at least, in ms
    public int HostDelayMs { get; set; } = 250;

    // How long a site may take to accept a connection, in seconds
    public int ConnectTimeoutSeconds { get; set; } = 10;

    // The most a page, a document or a screenshot may have, unpacked, in MB
    public int MaxBodyMegabytes { get; set; } = 50;

    // Host names, or host:port, that may have a private address; every other one that is private from here is refused
    public string[] AllowedPrivateHosts { get; set; } = [];

    // Public addresses or CIDR networks that are off limits too, such as this server's own when it is behind a NAT
    public string[] RefusedAddresses { get; set; } = [];

    // How long a host that needed a browser starts there, in hours; 0 forgets
    public int RememberRungHours { get; set; } = 24;
}
