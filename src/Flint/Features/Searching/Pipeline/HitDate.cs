using System.Globalization;
using System.Text.RegularExpressions;

namespace Flint.Features.Searching.Pipeline;

/// <summary>The date of a news hit: ISO where it reads as one, else what the provider wrote.</summary>
internal static partial class HitDate
{
    private const int MaxLength = 100;

    public static string? Of(string? text)
    {
        var date = HitText.Of(text, MaxLength);
        if (date is null || !Year().IsMatch(date)) return date;

        // RoundtripKind adds no zone to a date that names none
        return DateTime.TryParse(date, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsed)
            ? parsed.ToString("yyyy-MM-dd'T'HH:mm:ssK", CultureInfo.InvariantCulture)
            : date;
    }

    // Without a year a parser makes one up
    [GeneratedRegex(@"\b\d{4}\b")]
    private static partial Regex Year();
}
