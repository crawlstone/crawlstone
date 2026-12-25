using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Features.Fetching;

[RuntimeSettings("Fetching", Order = 10)]
public sealed class FetchingOptions
{
    [Setting("Respect robots.txt", "Leaves alone what a site's robots.txt asks Crawlstone not to fetch.")]
    public bool RespectRobots { get; set; } = true;

    [Setting("Name in robots.txt", "The name whose rules Crawlstone follows; without any, those for everyone hold.")]
    public string RobotsAgent { get; set; } = "CrawlstoneBot";

    [Setting("User agent", "What Crawlstone calls itself to a site. Empty for that of its Chrome.")]
    public string UserAgent { get; set; } = "";

    [Setting("Languages", "The Accept-Language header of a request that names no languages.")]
    public string AcceptLanguage { get; set; } = "en-US,en;q=0.9";

    [Setting("Fetches per host", "How many fetches run at one host at the same time.")]
    public int HostConcurrency { get; set; } = 4;

    [Setting("Gap per host", "How far apart two fetches at one host start at least.", Unit = "ms")]
    public int HostDelayMs { get; set; } = 250;

    [Setting("Connect timeout", "How long a site may take to accept a connection.", Unit = "seconds")]
    public int ConnectTimeoutSeconds { get; set; } = 10;

    [Setting("Page size", "The most a page, a document or a screenshot may have, unpacked.", Unit = "MB")]
    public int MaxBodyMegabytes { get; set; } = 50;

    [Setting(
        "Allowed private hosts",
        "Host names, or host:port, that may have a private address. Every other private address is refused. "
        + "Behind a proxy Crawlstone can't see the address a name has there, so it refuses only "
        + "what is private seen from here.")]
    public string[] AllowedPrivateHosts { get; set; } = [];

    [Setting(
        "Refused addresses",
        "Addresses or CIDR networks of the internet that are off limits too. Enter the public address of this server "
        + "when it stands behind a NAT; the addresses of its own network interfaces are refused anyway.")]
    public string[] RefusedAddresses { get; set; } = [];

    [Setting("Remember what works", "How long a host that needed a browser starts there. 0 forgets.", Unit = "hours")]
    public int RememberRungHours { get; set; } = 24;
}
