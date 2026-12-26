using Crawlstone.Security.Options;
using Crawlstone.Security.ValueObjects;

namespace Crawlstone.Security.SignIn;

/// <summary>
/// Decides who signs people in.
/// The fake admin only in Development, with its switch on and no provider settings.
/// </summary>
public static class SignInModes
{
    public const string DevelopmentSwitch = "Crawlstone:DevelopmentSignIn";

    public const string IgnoreStoredSwitch = "Crawlstone:IgnoreStoredSignIn";

    public static SignInMode ModeOf(IConfiguration configuration, IHostEnvironment environment)
    {
        if (!IsOn(configuration, DevelopmentSwitch)) return SignInMode.IdentityProvider;

        // Refusing to start beats ignoring the switch: whoever set it believes the dashboard is open
        if (!environment.IsDevelopment())
            throw new InvalidOperationException($"{DevelopmentSwitch} is on outside Development; remove the setting");

        return HasProvider(configuration)
            ? SignInMode.IdentityProvider
            : SignInMode.Development;
    }

    /// <summary>
    /// Whether the configured provider signs in, whatever the dashboard stored: the way back in.
    /// </summary>
    public static bool IgnoresStored(IConfiguration configuration) => IsOn(configuration, IgnoreStoredSwitch);

    private static bool IsOn(IConfiguration configuration, string key)
    {
        var text = configuration[key];
        if (string.IsNullOrWhiteSpace(text)) return false;

        return bool.TryParse(text, out var isOn)
            ? isOn
            : throw new InvalidOperationException($"{key} is `{text}`. Write true or false");
    }

    private static bool HasProvider(IConfiguration configuration) =>
        IdentityProviderOptions.From(configuration).HasProvider;
}
