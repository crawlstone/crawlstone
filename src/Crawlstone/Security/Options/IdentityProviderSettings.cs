using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Security.SignIn;

namespace Crawlstone.Security.Options;

/// <summary>
/// The sign-in as the dashboard's settings show it.
/// </summary>
public static class IdentityProviderSettings
{
    private static readonly EditableSetting[] Settings =
    [
        new(
            Name: nameof(IdentityProviderOptions.Authority),
            Label: "Issuer",
            Help: "The issuer URL of the provider, such as https://auth.example.com/crawlstone/."),
        new(
            Name: nameof(IdentityProviderOptions.ClientId),
            Label: "Client ID",
            Help: "The ID the provider gave Crawlstone."),
        new(
            Name: nameof(IdentityProviderOptions.ClientSecret),
            Label: "Client secret",
            Help: "The secret that belongs to the client ID.",
            IsSecret: true)
        {
            SentTo = nameof(IdentityProviderOptions.Authority)
        },
        new(
            Name: nameof(IdentityProviderOptions.RequiredGroup),
            Label: "Required group",
            Help: "Only its members may open the dashboard. This holds at once, also for you."),
        new(
            Name: nameof(IdentityProviderOptions.GroupsClaim),
            Label: "Groups claim",
            Help: "The ID token claim with the groups, such as groups or roles. This holds at once, also for you."),
        new(
            Name: nameof(IdentityProviderOptions.Scope),
            Label: "Scopes",
            Help: "Separated by spaces. One of them must bring the groups into the ID token.")
    ];

    // As the environment writes it, where whoever is locked out has to set it
    private const string Variable = "OIDC_IGNORE_STORED";

    public static EditableSection SectionFor(IConfiguration configuration) =>
        new(IdentityProviderOptions.Section, "Sign-in", Settings)
        {
            Note = "An OpenID Connect provider that signs people in beside the local admin. Without an issuer, a "
                + "client ID and a secret there is none. If wrong values keep you out, start Crawlstone with "
                + $"{Variable}=true.",
            IgnoredBy = SignInModes.IgnoresStored(configuration)
                ? Variable
                : null
        };
}
