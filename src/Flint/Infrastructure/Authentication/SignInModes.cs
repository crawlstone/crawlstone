namespace Flint.Infrastructure.Authentication;

// Decides who signs people in: the fake admin only in Development, with its switch on and no Authentik settings
public static class SignInModes
{
    public const string DevelopmentSwitch = "Flint:DevelopmentSignIn";

    public static SignInMode ModeOf(IConfiguration configuration, IHostEnvironment environment)
    {
        if (!configuration.GetValue<bool>(DevelopmentSwitch)) return SignInMode.Authentik;

        // Refusing to start beats ignoring the switch: whoever set it believes the dashboard is open
        if (!environment.IsDevelopment())
            throw new InvalidOperationException($"{DevelopmentSwitch} is on outside Development; remove the setting");

        return HasProvider(configuration)
            ? SignInMode.Authentik
            : SignInMode.Development;
    }

    private static bool HasProvider(IConfiguration configuration) =>
        configuration
            .GetSection(AuthentikOptions.Section)
            .Get<AuthentikOptions>() is { HasProvider: true };
}
