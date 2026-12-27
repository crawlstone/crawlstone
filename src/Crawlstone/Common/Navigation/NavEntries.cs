using Crawlstone.Ui.Foundations.Icons;

namespace Crawlstone.Common.Navigation;

/// <summary>
/// The dashboard's pages in the sidebar's order.
/// </summary>
public static class NavEntries
{
    public const string Home = "/";

    private const string Build = "Build";

    private const string Monitor = "Monitor";

    private const string Manage = "Manage";

    public static IReadOnlyList<NavEntry> All { get; } =
    [
        new("Activity", Home, IconName.Activity, 'a'),
        new("Playground", "/playground", IconName.FlaskConical, 'p', Build),
        new("API keys", "/api-keys", IconName.KeyRound, 'k', Build),
        new("Jobs", "/jobs", IconName.Layers, 'j', Monitor),
        new("Request log", "/request-log", IconName.ScrollText, 'r', Monitor),
        new("Proxies", "/proxies", IconName.Globe, 'x', Manage),
        new("Settings", "/settings", IconName.Settings, 's', Manage),
        new("Audit log", "/audit-log", IconName.ShieldCheck, 'l', Manage)
    ];
}
