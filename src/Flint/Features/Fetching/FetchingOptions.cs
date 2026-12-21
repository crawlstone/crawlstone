using System.ComponentModel.DataAnnotations;

namespace Flint.Features.Fetching;

public sealed class FetchingOptions
{
    public const string Section = "Flint:Fetching";

    public bool RespectRobots { get; set; } = true;

    // The product token looked up in robots.txt
    [Required]
    [RegularExpression("^[A-Za-z_-]+$")]
    public string RobotsAgent { get; set; } = "FlintBot";

    // Empty for that of the shipped Chrome
    public string UserAgent { get; set; } = "";

    [Required]
    public string AcceptLanguage { get; set; } = "en-US,en;q=0.9";

    [Range(1, 64)]
    public int HostConcurrency { get; set; } = 4;

    [Range(0, 60_000)]
    public int HostDelayMs { get; set; } = 250;

    [Range(1, 60)]
    public int ConnectTimeoutSeconds { get; set; } = 10;

    [Range(1, 500)]
    public int MaxBodyMegabytes { get; set; } = 50;

    // Host names or host:port that may have a private address
    public string[] AllowedPrivateHosts { get; set; } = [];

    // Addresses or networks of the internet that are off limits as well, such as the server's own behind a NAT
    public string[] RefusedAddresses { get; set; } = [];

    [Range(0, 720)]
    public int RememberRungHours { get; set; } = 24;
}
