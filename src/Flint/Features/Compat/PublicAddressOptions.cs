namespace Flint.Features.Compat;

/// <summary>Where Flint is reached from outside, for links that no request gives an address to.</summary>
public sealed class PublicAddressOptions
{
    public const string Section = "Flint";

    // Such as https://flint.example.com; empty takes the address of the request
    public string PublicUrl { get; set; } = "";

    public bool IsValid =>
        PublicUrl.Length == 0
        || (Uri.TryCreate(PublicUrl, UriKind.Absolute, out var url)
            && (url.Scheme == Uri.UriSchemeHttps || url.Scheme == Uri.UriSchemeHttp)
            && url is { Query: "", Fragment: "", UserInfo: "" });
}
