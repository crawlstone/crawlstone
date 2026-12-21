using Flint.Components.Ui.Foundations;

namespace Flint.Components.Shell.Navigation;

// The dashboard's pages in the sidebar's order (docs/request.md §9)
public static class NavEntries
{
    public const string Home = "/";

    public static IReadOnlyList<NavEntry> All { get; } =
    [
        new("Activity", Home, IconName.Activity),
        new("Playground", "/playground", IconName.Terminal),
        new("Jobs", "/jobs", IconName.Layers),
        new("Request log", "/request-log", IconName.ScrollText),
        new("API keys", "/api-keys", IconName.KeyRound),
        new("Proxies", "/proxies", IconName.Globe),
        new("Settings", "/settings", IconName.Settings),
        new("Audit log", "/audit-log", IconName.ShieldCheck)
    ];
}
