using System.Globalization;

namespace Flint.Features.Audit.Pages;

// How an entry reads to a person
public static class AuditWords
{
    // What Flint did by itself has nobody's name
    public static string ActorOf(AuditEntry entry) => entry.Actor ?? "Flint";

    // Only settings hold the raw words of a switch
    public static string ValueOf(string area, string? value) =>
        value switch
        {
            null or "" => "empty",
            "true" when area == "Settings" => "On",
            "false" when area == "Settings" => "Off",
            _ => value
        };

    public static string DayOf(DateOnly day, DateOnly today) =>
        (today.DayNumber - day.DayNumber) switch
        {
            0 => "Today",
            1 => "Yesterday",
            _ => day.ToString("dddd, d MMMM yyyy", CultureInfo.InvariantCulture)
        };
}
