namespace Crawlstone.Engine.Features.Compat;

/// <summary>
/// Where Crawlstone is reached from outside, for links in webhooks and in answers to requests for that host.
/// </summary>
public sealed class PublicAddressOptions
{
    public const string Section = "Crawlstone";

    /// <summary>
    /// Such as <c>https://crawlstone.example.com</c>.
    /// Empty takes the address of the request, and the links of a webhook are then paths.
    /// </summary>
    public string PublicUrl { get; set; } = "";
}
