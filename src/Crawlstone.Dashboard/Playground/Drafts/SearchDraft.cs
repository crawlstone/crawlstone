using System.Globalization;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Search.Requests;
using FluentValidation;

namespace Crawlstone.Dashboard.Playground.Drafts;

/// <summary>
/// A search as its fields stand on the page; a new one asks for what the API does by default.
/// </summary>
public sealed class SearchDraft
{
    /// <summary>
    /// The <see cref="Range"/> that takes <see cref="From"/> and <see cref="To"/>.
    /// </summary>
    public const string CustomRange = "Custom";

    /// <summary>
    /// The words to search for.
    /// </summary>
    public string Query { get; set; } = "";

    /// <summary>
    /// The most hits of each source, as typed, empty for the default.
    /// </summary>
    public string Limit { get; set; } = "";

    /// <summary>
    /// The kinds of hits to search for; a request needs at least one.
    /// </summary>
    public SortedSet<SearchSource> Sources { get; } = [SearchSource.Web];

    /// <summary>
    /// The time the hits are narrowed to: a preset, <see cref="CustomRange"/> or empty for any time.
    /// </summary>
    public string Range { get; set; } = "";

    /// <summary>
    /// The first day of a custom range, as <c>yyyy-MM-dd</c>.
    /// </summary>
    public string From { get; set; } = "";

    /// <summary>
    /// The last day of a custom range, as <c>yyyy-MM-dd</c>.
    /// </summary>
    public string To { get; set; } = "";

    /// <summary>
    /// The two-letter code of the country to search in, empty for none.
    /// </summary>
    public string Country { get; set; } = "";

    /// <summary>
    /// The language to search in, such as <c>de</c> or <c>de-AT</c>, empty for none.
    /// </summary>
    public string Language { get; set; } = "";

    /// <summary>
    /// The only domains hits may come from, one per line or with commas, empty for all.
    /// </summary>
    public string IncludeDomains { get; set; } = "";

    /// <summary>
    /// Domains whose hits are left out, one per line or with commas.
    /// </summary>
    public string ExcludeDomains { get; set; } = "";

    /// <summary>
    /// Whether adult results are filtered out.
    /// </summary>
    public bool SafeSearch { get; set; }

    /// <summary>
    /// The time for the whole search with its scrapes, in milliseconds, as typed, empty for the default.
    /// </summary>
    public string TimeoutMs { get; set; } = "";

    /// <summary>
    /// Whether every hit is scraped too.
    /// </summary>
    public bool ReadPages { get; set; }

    /// <summary>
    /// The request, only to be sent when the draft is valid: what can't be read is left at its default.
    /// </summary>
    public SearchRequest Read()
    {
        var standard = new SearchRequest
        {
            Query = Query.Trim()
        };

        return standard with
        {
            Limit = DraftText.NumberOf(Limit) ?? standard.Limit,
            Sources = [.. Sources],
            TimeRange = ReadRange(),
            Country = DraftText.OrNull(Country),
            Language = DraftText.OrNull(Language),
            IncludeDomains = DraftText.WordsOf(IncludeDomains),
            ExcludeDomains = DraftText.WordsOf(ExcludeDomains),
            SafeSearch = SafeSearch,
            TimeoutMs = DraftText.NumberOf(TimeoutMs) ?? standard.TimeoutMs,
            Scrape = ReadPages ? new ScrapeOptions() : null
        };
    }

    internal static DateOnly? DayOf(string text) =>
        DateOnly.TryParseExact(
            text.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)
            ? day
            : null;

    // What is always seen; whatever else is wrong stands under "Options"
    public static bool IsOption(string field) => field is not ("query" or "sources");

    private TimeRange? ReadRange()
    {
        if (Range != CustomRange)
            return Enum.TryParse<TimeRangePreset>(Range, out var preset) ? new TimeRange(preset) : null;

        return new TimeRange(null, DayOf(From), DayOf(To));
    }
}

internal sealed class SearchDraftValidator : AbstractValidator<SearchDraft>
{
    public SearchDraftValidator()
    {
        RuleFor(draft => draft.Query)
            .NotEmpty()
            .WithMessage("Enter what to search for.")
            .OverridePropertyName("query");

        RuleFor(draft => draft.Sources)
            .NotEmpty()
            .WithMessage("Choose at least one source.")
            .OverridePropertyName("sources");

        RuleFor(draft => draft.Limit)
            .WholeNumber()
            .OverridePropertyName("limit");

        RuleFor(draft => draft.From)
            .Must((draft, _) => AreInOrder(draft.From, draft.To))
            .When(draft => draft.Range == SearchDraft.CustomRange)
            .WithMessage("Enter both days as 2026-12-31, the earlier one first.")
            .OverridePropertyName("timeRange");

        RuleFor(draft => draft.TimeoutMs)
            .WholeNumber()
            .OverridePropertyName("timeoutMs");
    }

    private static bool AreInOrder(string first, string last) =>
        SearchDraft.DayOf(first) is { } from && SearchDraft.DayOf(last) is { } to && from <= to;
}
