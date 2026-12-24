using System.Globalization;
using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Audit;

namespace Crawlstone.Features.Audit.Pages;

// How an entry reads to a person
public static class AuditWords
{
    // What Crawlstone did by itself has nobody's name
    public static string ActorOf(AuditEntry entry) => entry.Actor ?? AuditEntry.Crawlstone;

    // Something new had no value before, so there is no before to show
    public static bool IsNew(AuditEntry entry) => entry.Changes.All(change => change.IsSecret || change.Old is null);

    // Settings hold the raw words of a switch and of the search providers, proxies the name of their scheme
    public static string ValueOf(string area, string label, string? value) =>
        value switch
        {
            null or "" => "empty",
            "true" when area == "Settings" => "On",
            "false" when area == "Settings" => "Off",
            _ when area == "Settings" => NameProviders(value),
            "Http" or "Https" or "Socks5" when (area, label) == ("Proxies", "Scheme") => value.ToUpperInvariant(),
            _ => value
        };

    public static string DayOf(DateOnly day, DateOnly today) =>
        (today.DayNumber - day.DayNumber) switch
        {
            0 => "Today",
            1 => "Yesterday",
            _ => day.ToString("dddd, d MMMM yyyy", CultureInfo.InvariantCulture)
        };

    // Entries older than the provider's label hold its enum name, one line of a list each
    private static string NameProviders(string value)
    {
        var lines = value
            .Split('\n')
            .Select(line => line == "SearXng" ? "SearXNG" : line);

        return string.Join('\n', lines);
    }
}
