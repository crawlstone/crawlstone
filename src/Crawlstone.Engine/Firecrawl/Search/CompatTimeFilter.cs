using System.Globalization;
using Crawlstone.Engine.Firecrawl.Requests;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Search.Requests;

namespace Crawlstone.Engine.Firecrawl.Search;

// Firecrawl's `tbs`, which is Google's, and its `date` as a time range
internal sealed record CompatTimeFilter(TimeRange? Range, bool SortsByDate, IReadOnlyList<string> Warnings)
{
    private const string Tbs = "tbs";
    private const string Date = "date";
    // The providers want two days, and no page is older
    private static readonly DateOnly Earliest = new(1970, 1, 1);

    private static readonly string[] TbsDays = ["M/d/yyyy"];
    private static readonly string[] IsoDays = ["yyyy-MM-dd"];

    // The days without an end go to today
    public static CompatTimeFilter Of(string? tbs, CompatDateRange? date, DateOnly today)
    {
        if (date is not null && !string.IsNullOrWhiteSpace(tbs))
            throw CompatRefusals.Of(Date, "`date` and `tbs` can't be sent together.");

        if (date is not null) return new(RangeOf(Date, date.From, date.To, today), false, []);

        return string.IsNullOrWhiteSpace(tbs)
            ? new(null, false, [])
            : OfTbs(tbs, today);
    }

    private static CompatTimeFilter OfTbs(string tbs, DateOnly today)
    {
        var parts = tbs
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(part => part.Split(':', 2))
            .ToList();

        var named = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var part in parts)
        {
            if (part is not [var name, var value] || !named.TryAdd(name, value)) throw Unreadable();
        }

        var hasUnknown = named.Keys.Any(name => name is not ("qdr" or "sbd" or "cdr" or "cd_min" or "cd_max"));
        var isCustom = named.ContainsKey("cdr") || named.ContainsKey("cd_min") || named.ContainsKey("cd_max");
        if (hasUnknown || (isCustom && named.ContainsKey("qdr"))) throw Unreadable();

        var sorts = named.GetValueOrDefault("sbd") is "1";
        if (isCustom)
        {
            var (from, to) = (named.GetValueOrDefault("cd_min"), named.GetValueOrDefault("cd_max"));
            var custom = RangeOf(Tbs, from, to, today);
            return new(custom, sorts, []);
        }

        if (!named.TryGetValue("qdr", out var age)) return new(null, sorts, []);

        var preset = age switch
        {
            "h" or "d" => TimeRangePreset.Day,
            "w" => TimeRangePreset.Week,
            "m" => TimeRangePreset.Month,
            "y" => TimeRangePreset.Year,
            _ => throw Unreadable()
        };
        string[] warnings = age is "h"
            ? ["Crawlstone searches no span shorter than a day, so `qdr:h` was treated as `qdr:d`."]
            : [];

        return new(new TimeRange(preset), sorts, warnings);
    }

    private static TimeRange RangeOf(string field, string? from, string? to, DateOnly today)
    {
        var formats = field == Date ? IsoDays : TbsDays;
        var (first, last) = (DayOf(field, from, formats), DayOf(field, to, formats));
        if (first is null && last is null) throw CompatRefusals.Of(field, $"`{field}` needs a day.");

        var range = new TimeRange(null, first ?? Earliest, last ?? today);
        return range.From <= range.To
            ? range
            : throw CompatRefusals.Of(field, $"The first day of `{field}` is after its last.");
    }

    private static DateOnly? DayOf(string field, string? text, string[] formats)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;

        return DateOnly.TryParseExact(
            text, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)
            ? day
            : throw CompatRefusals.Of(field, $"`{field}` holds a day Crawlstone cannot read.");
    }

    private static CrawlstoneException Unreadable() =>
        CompatRefusals.Of(
            Tbs,
            "Crawlstone does not support this `tbs`. It takes `qdr:h|d|w|m|y`, " +
            "`cdr:1,cd_min:M/D/YYYY,cd_max:M/D/YYYY` and `sbd:1`.");
}
