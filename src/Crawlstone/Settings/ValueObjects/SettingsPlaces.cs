using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Ui.Foundations.Icons;

namespace Crawlstone.Settings.ValueObjects;

/// <summary>
/// Where each section of the settings is shown, in the order of the list.
/// </summary>
public static class SettingsPlaces
{
    private const string Pages = "Fetching";

    private const string Results = "Results";

    private const string Runs = "Runs";

    private const string App = "System";

    public static IReadOnlyList<SettingsPlace> All { get; } =
    [
        new("Fetch", IconName.Download, Pages, ["Fetch"]),
        new("Browser", IconName.Monitor, Pages, ["Browser"]),
        new("Proxies", IconName.Globe, Pages, ["Proxies"]),
        new("Cache", IconName.RotateCcwClock, Pages, ["Cache"]),
        new("Content", IconName.FileText, Results, ["Content"]),
        new("Language model", IconName.Bot, Results, ["Llm"]),
        new("Search", IconName.Search, Results, ["Search", "SearXng", "Brave", "Serper", "Litescrape"]),
        new("Jobs", IconName.Layers, Runs, ["Jobs"]),
        new("Limits", IconName.SlidersHorizontal, Runs, ["Limits"]),
        new("Webhooks", IconName.Bell, Runs, ["Webhooks"]),
        new("Sign-in", IconName.Users, App, ["Oidc"]),
        new("Retention", IconName.Calendar, App, ["Retention"])
    ];

    /// <summary>
    /// The places of the sections this host can edit.
    /// A section nobody gave a place gets one of its own at the end.
    /// </summary>
    public static IReadOnlyList<SettingsPlace> Of(IReadOnlyList<EditableSection> sections)
    {
        var known = All.Where(place => sections.Any(section => place.Sections.Contains(section.Key)));

        var others = sections
            .Where(section => !All.Any(place => place.Sections.Contains(section.Key)))
            .Select(section => new SettingsPlace(section.Title, IconName.Settings, App, [section.Key]));

        return [.. known, .. others];
    }
}
