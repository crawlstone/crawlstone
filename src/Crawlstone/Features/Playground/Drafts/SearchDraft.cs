using System.Globalization;
using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Scraping;
using Crawlstone.Engine.Features.Searching;

namespace Crawlstone.Features.Playground.Drafts;

/// <summary>A search as its fields stand on the page; a new one asks for what the API does by default.</summary>
public sealed class SearchDraft
{
    // A preset by its name, `Custom` for the two days, or nothing for any time
    public const string CustomRange = "Custom";

    public string Query { get; set; } = "";

    public string Limit { get; set; } = "";

    public SortedSet<SearchSource> Sources { get; } = [SearchSource.Web];

    public string Range { get; set; } = "";

    public string From { get; set; } = "";

    public string To { get; set; } = "";

    public string Country { get; set; } = "";

    public string Language { get; set; } = "";

    public string IncludeDomains { get; set; } = "";

    public string ExcludeDomains { get; set; } = "";

    public bool SafeSearch { get; set; }

    public string TimeoutMs { get; set; } = "";

    public bool ReadPages { get; set; }

    /// <summary>The request, only to be sent when nothing was added to the problems.</summary>
    public SearchRequest Read(DraftProblems problems)
    {
        var standard = new SearchRequest
        {
            Query = problems.Text("query", Query, "Enter what to search for.").Trim()
        };

        if (Sources.Count == 0) problems.Add("sources", "Choose at least one source.");

        return standard with
        {
            Limit = problems.Number("limit", Limit) ?? standard.Limit,
            Sources = [.. Sources],
            TimeRange = ReadRange(problems),
            Country = DraftText.OrNull(Country),
            Language = DraftText.OrNull(Language),
            IncludeDomains = DraftText.WordsOf(IncludeDomains),
            ExcludeDomains = DraftText.WordsOf(ExcludeDomains),
            SafeSearch = SafeSearch,
            TimeoutMs = problems.Number("timeoutMs", TimeoutMs) ?? standard.TimeoutMs,
            Scrape = ReadPages ? new ScrapeOptions() : null
        };
    }

    private TimeRange? ReadRange(DraftProblems problems)
    {
        if (Range != CustomRange)
            return Enum.TryParse<TimeRangePreset>(Range, out var preset) ? new TimeRange(preset) : null;

        var (from, to) = (DayOf(From), DayOf(To));
        if (from is null || to is null || from > to)
            problems.Add("timeRange", "Enter both days as 2026-12-31, the earlier one first.");

        return new TimeRange(null, from, to);
    }

    private static DateOnly? DayOf(string text) =>
        DateOnly.TryParseExact(
            text.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)
            ? day
            : null;
}
