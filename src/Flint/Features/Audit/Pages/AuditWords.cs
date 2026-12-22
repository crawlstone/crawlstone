using System.Globalization;
using Flint.Components.Words;
using Flint.Features.Searching;

namespace Flint.Features.Audit.Pages;

// How an entry reads to a person
public static class AuditWords
{
    // What Flint did by itself has nobody's name
    public static string ActorOf(AuditEntry entry) => entry.Actor ?? "Flint";

    // Something new had no value before, so there is no before to show
    public static bool IsNew(AuditEntry entry) => entry.Changes.All(change => change.IsSecret || change.Old is null);

    // Only settings hold the raw words of a switch and of the search providers
    public static string ValueOf(string area, string? value) =>
        value switch
        {
            null or "" => "empty",
            "true" when area == "Settings" => "On",
            "false" when area == "Settings" => "Off",
            _ when area == "Settings" => NameProviders(value),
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
            .Select(line => line == nameof(SearchProviderKind.SearXng) ? SearchProviderKind.SearXng.Label : line);

        return string.Join('\n', lines);
    }
}
