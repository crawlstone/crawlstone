using Crawlstone.Security.SignIn;

namespace Crawlstone.Security.Options;

// The OpenID Connect provider that signs people in to the dashboard
public sealed class IdentityProviderOptions
{
    public const string Section = "Crawlstone:OpenIdConnect";

    // The issuer URL, whose `.well-known/openid-configuration` describes the provider
    public string Authority { get; set; } = "";

    public string ClientId { get; set; } = "";

    // Comes from an environment variable and is never logged
    public string ClientSecret { get; set; } = "";

    // Only members of this group may open the dashboard
    public string RequiredGroup { get; set; } = "";

    // The id token claim that lists the groups
    public string GroupsClaim { get; set; } = IdentityClaims.Groups;

    // Space-separated, as OpenID Connect writes them
    public string Scope { get; set; } = "openid profile email";

    public static IdentityProviderOptions From(IConfiguration configuration) =>
        configuration
            .GetSection(Section)
            .Get<IdentityProviderOptions>() ?? new IdentityProviderOptions();

    // The group, its claim and the scope have defaults, so they alone don't make a provider
    public bool HasProvider => Authority.Length > 0 || ClientId.Length > 0 || ClientSecret.Length > 0;
}
