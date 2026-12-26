using Crawlstone.Security.SignIn;

namespace Crawlstone.Security.Options;

/// <summary>
/// The OpenID Connect provider that signs people in to the dashboard, the settings <c>Crawlstone:OpenIdConnect</c>.
/// </summary>
public sealed class IdentityProviderOptions
{
    /// <summary>
    /// The configuration section of these options.
    /// </summary>
    public const string Section = "Crawlstone:OpenIdConnect";

    /// <summary>
    /// The issuer URL, whose <c>.well-known/openid-configuration</c> describes the provider.
    /// </summary>
    public string Authority { get; set; } = "";

    /// <summary>
    /// The ID the provider gave Crawlstone.
    /// </summary>
    public string ClientId { get; set; } = "";

    /// <summary>
    /// The secret of the client, from an environment variable and never logged.
    /// </summary>
    public string ClientSecret { get; set; } = "";

    /// <summary>
    /// The group whose members alone may open the dashboard.
    /// </summary>
    public string RequiredGroup { get; set; } = "";

    /// <summary>
    /// The ID token claim that lists the groups.
    /// </summary>
    public string GroupsClaim { get; set; } = IdentityClaims.Groups;

    /// <summary>
    /// The scopes to ask for, separated by spaces.
    /// </summary>
    public string Scope { get; set; } = "openid profile email";

    public static IdentityProviderOptions From(IConfiguration configuration) =>
        configuration
            .GetSection(Section)
            .Get<IdentityProviderOptions>() ?? new IdentityProviderOptions();

    /// <summary>
    /// Whether a provider is set up: an issuer, a client ID or a secret is filled in.
    /// </summary>
    public bool HasProvider => Authority.Length > 0 || ClientId.Length > 0 || ClientSecret.Length > 0;
}
