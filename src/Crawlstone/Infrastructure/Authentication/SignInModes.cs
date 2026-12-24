using Crawlstone.Engine.Infrastructure.Authentication;

namespace Crawlstone.Infrastructure.Authentication;

// Decides who signs people in: the fake admin only in Development, with its switch on and no Authentik settings
public static class SignInModes
{
    public const string DevelopmentSwitch = "Crawlstone:DevelopmentSignIn";

    public static SignInMode ModeOf(IConfiguration configuration, IHostEnvironment environment)
    {
        if (!IsOn(configuration[DevelopmentSwitch])) return SignInMode.Authentik;

        // Refusing to start beats ignoring the switch: whoever set it believes the dashboard is open
        if (!environment.IsDevelopment())
            throw new InvalidOperationException($"{DevelopmentSwitch} is on outside Development; remove the setting");

        return HasProvider(configuration)
            ? SignInMode.Authentik
            : SignInMode.Development;
    }

    private static bool IsOn(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return false;

        return bool.TryParse(text, out var isOn)
            ? isOn
            : throw new InvalidOperationException($"{DevelopmentSwitch} is `{text}`. Write true or false");
    }

    private static bool HasProvider(IConfiguration configuration) =>
        configuration
            .GetSection(AuthentikOptions.Section)
            .Get<AuthentikOptions>() is { HasProvider: true };
}
