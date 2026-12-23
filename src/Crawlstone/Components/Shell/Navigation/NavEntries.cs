using Crawlstone.Components.Ui.Foundations;

namespace Crawlstone.Components.Shell.Navigation;

// The dashboard's pages in the sidebar's order (docs/request.md §9), each with the letter that follows g to open it
public static class NavEntries
{
    public const string Home = "/";

    public static IReadOnlyList<NavEntry> All { get; } =
    [
        new("Activity", Home, IconName.Activity, 'a'),
        new("Playground", "/playground", IconName.Terminal, 'p'),
        new("Jobs", "/jobs", IconName.Layers, 'j'),
        new("Request log", "/request-log", IconName.ScrollText, 'r'),
        new("API keys", "/api-keys", IconName.KeyRound, 'k', IsConfiguration: true),
        new("Proxies", "/proxies", IconName.Globe, 'x', IsConfiguration: true),
        new("Settings", "/settings", IconName.Settings, 's', IsConfiguration: true),
        new("Audit log", "/audit-log", IconName.ShieldCheck, 'l', IsConfiguration: true)
    ];
}
