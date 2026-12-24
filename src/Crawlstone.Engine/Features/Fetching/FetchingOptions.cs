using System.ComponentModel.DataAnnotations;
using Crawlstone.Engine.Features.Fetching.Addresses;
using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Features.Fetching;

[RuntimeSettings("Fetching", Order = 10)]
public sealed class FetchingOptions : IValidatableObject
{
    // A line break would start a header of its own
    private const string HeaderText = "^[ -~]*$";

    private const string HeaderProblem = "{0} takes plain letters, digits and signs, no accents.";

    [Setting("Respect robots.txt", "Leaves alone what a site's robots.txt asks Crawlstone not to fetch.")]
    public bool RespectRobots { get; set; } = true;

    [Setting("Name in robots.txt", "The name whose rules Crawlstone follows; without any, those for everyone hold.")]
    [Required]
    [RegularExpression("^[A-Za-z_-]+$", ErrorMessage = "{0} takes letters, hyphens and underscores.")]
    public string RobotsAgent { get; set; } = "CrawlstoneBot";

    [Setting("User agent", "What Crawlstone calls itself to a site. Empty for that of its Chrome.")]
    [RegularExpression(HeaderText, ErrorMessage = HeaderProblem)]
    public string UserAgent { get; set; } = "";

    [Setting("Languages", "The Accept-Language header of a request that names no languages.")]
    [Required, RegularExpression(HeaderText, ErrorMessage = HeaderProblem)]
    public string AcceptLanguage { get; set; } = "en-US,en;q=0.9";

    [Setting("Fetches per host", "How many fetches run at one host at the same time."), Range(1, 64)]
    public int HostConcurrency { get; set; } = 4;

    [Setting("Gap per host", "How far apart two fetches at one host start at least.", Unit = "ms"), Range(0, 60_000)]
    public int HostDelayMs { get; set; } = 250;

    [Setting("Connect timeout", "How long a site may take to accept a connection.", Unit = "seconds"), Range(1, 60)]
    public int ConnectTimeoutSeconds { get; set; } = 10;

    [Setting("Page size", "The most a page, a document or a screenshot may have, unpacked.", Unit = "MB")]
    [Range(1, 500)]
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
    [Range(0, 720)]
    public int RememberRungHours { get; set; } = 24;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (AllowedPrivateHosts.Any(entry => AllowedHost.Parse(entry) is null))
            yield return new ValidationResult(
                "Allowed private hosts takes host names or host:port.", [nameof(AllowedPrivateHosts)]);

        if (RefusedAddresses.Any(entry => RefusedNetwork.Parse(entry) is null))
            yield return new ValidationResult(
                "Refused addresses takes IP addresses or CIDR networks.", [nameof(RefusedAddresses)]);
    }
}
