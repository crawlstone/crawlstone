using System.Globalization;
using System.Text.RegularExpressions;

namespace Crawlstone.Engine.Features.Searching.Pipeline;

/// <summary>The date of a news hit: ISO where it reads as one in a single way, else what the provider wrote.</summary>
internal static partial class HitDate
{
    private const int MaxLength = 100;

    // Outside of them a year is of another calendar: Thailand writes 2569 for 2026
    private const int FirstYear = 1900;

    private const int LastYear = 2200;

    private static readonly string[] DayAndMonth = ["d/M/yyyy", "M/d/yyyy", "d.M.yyyy"];

    public static string? Of(string? text)
    {
        var words = HitText.Of(text, MaxLength);
        if (words is null) return null;

        return ReadingOf(words) is { Year: >= FirstYear and <= LastYear } date
            ? date.ToString("yyyy-MM-dd'T'HH:mm:ssK", CultureInfo.InvariantCulture)
            : words;
    }

    private static DateTime? ReadingOf(string words)
    {
        if (!Unmistakable().IsMatch(words)) return ReadingOfNumbers(words);

        // RoundtripKind adds no zone to a date that names none
        return DateTime.TryParse(words, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var date)
            ? date
            : null;
    }

    // `9/1/2025` is one day in Boston and another in Vienna, `9/30/2025` is none in Vienna
    private static DateTime? ReadingOfNumbers(string words)
    {
        var readings = DayAndMonth
            .Select(format => ReadingOf(words, format))
            .OfType<DateTime>()
            .Distinct()
            .ToList();

        return readings is [var only]
            ? only
            : null;
    }

    private static DateTime? ReadingOf(string words, string format) =>
        DateTime.TryParseExact(words, format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;

    // The year first, or an English month beside a day and a year: a parser makes up what is missing
    [GeneratedRegex(
        @"^\d{4}[-/]\d{1,2}[-/]\d{1,2}(?!\d)"
        + @"|^(?=.*\b(jan|feb|mar|apr|may|jun|jul|aug|sep|oct|nov|dec))(?=.*(?<![\d:])\d{1,2}(?![\d:]))(?=.*\b\d{4}\b)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Unmistakable();
}
