using System.ComponentModel.DataAnnotations;

namespace Flint.Infrastructure.Authentication;

// The Authentik application that signs people in to the dashboard
public sealed class AuthentikOptions
{
    public const string Section = "Flint:Authentik";

    // The issuer URL, whose `.well-known/openid-configuration` describes the provider
    [Required]
    [Url]
    public string Authority { get; set; } = "";

    [Required]
    public string ClientId { get; set; } = "";

    // Comes from an environment variable and is never logged
    [Required]
    public string ClientSecret { get; set; } = "";

    // Only members of this Authentik group may open the dashboard
    [Required]
    public string RequiredGroup { get; set; } = "";

    // Space-separated, as OpenID Connect writes them
    [Required]
    public string Scope { get; set; } = "openid profile email";

    // The group and the scope have defaults, so they alone don't make a provider
    public bool HasProvider => Authority.Length > 0 || ClientId.Length > 0 || ClientSecret.Length > 0;
}
