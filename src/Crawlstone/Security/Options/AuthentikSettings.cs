using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Security.SignIn;

namespace Crawlstone.Security.Options;

/// <summary>The sign-in as the dashboard's settings show it.</summary>
public static class AuthentikSettings
{
    private static readonly EditableSetting[] Settings =
    [
        new(
            Name: nameof(AuthentikOptions.Authority),
            Label: "Issuer",
            Help: "The issuer URL of the provider, such as https://auth.example.com/application/o/crawlstone/."),
        new(
            Name: nameof(AuthentikOptions.ClientId),
            Label: "Client ID",
            Help: "The ID the provider gave Crawlstone."),
        new(
            Name: nameof(AuthentikOptions.ClientSecret),
            Label: "Client secret",
            Help: "The secret that belongs to the client ID.",
            IsSecret: true),
        new(
            Name: nameof(AuthentikOptions.RequiredGroup),
            Label: "Required group",
            Help: "Only its members may open the dashboard. This holds at once, also for you."),
        new(
            Name: nameof(AuthentikOptions.Scope),
            Label: "Scopes",
            Help: "Separated by spaces. One of them must bring the groups into the ID token.")
    ];

    // As the environment writes it, where whoever is locked out has to set it
    private static readonly string Variable = SignInModes.IgnoreStoredSwitch.Replace(":", "__");

    public static EditableSection SectionFor(IConfiguration configuration) =>
        new(AuthentikOptions.Section, "Sign-in", Settings)
        {
            Note = $"Wrong values keep everybody out. To get back in, start Crawlstone with {Variable}=true.",
            IgnoredBy = SignInModes.IgnoresStored(configuration)
                ? Variable
                : null
        };
}
