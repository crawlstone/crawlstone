namespace Crawlstone.Engine.Features.Compat;

/// <summary>Where Crawlstone is reached from outside, for links that no request gives an address to.</summary>
public sealed class PublicAddressOptions
{
    public const string Section = "Crawlstone";

    // Such as https://crawlstone.example.com; empty takes the address of the request
    public string PublicUrl { get; set; } = "";
}
