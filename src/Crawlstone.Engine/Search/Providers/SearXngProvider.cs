using System.Globalization;
using Crawlstone.Engine.Search.Options;
using Crawlstone.Engine.Search.Requests;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Search.Providers;

// The query goes in the body, so no logged address holds it
internal sealed class SearXngProvider(
    IHttpClientFactory clients, IOptionsMonitor<SearXngOptions> options, TimeProvider time)
    : ISearchProvider
{
    public const string ClientName = "Crawlstone.Search.SearXng";

    // Without any language its engines go by where the server stands. Its own `default_lang` still wins, and
    // words of another language still find pages in it
    private const string FallbackLanguage = "en";

    private readonly SearXngEngines _engines = new(time);

    public SearchProviderKind Kind => SearchProviderKind.SearXng;

    public bool IsConfigured => options.CurrentValue.BaseUrl.Length > 0;

    public IReadOnlySet<SearchSource> Sources { get; } =
        new HashSet<SearchSource> { SearchSource.Web, SearchSource.News, SearchSource.Images };

    public async Task<ProviderResult> SearchAsync(ProviderQuery query, CancellationToken cancellationToken)
    {
        var range = RangeOf(query.TimeRange);
        var address = options.CurrentValue.BaseUrl.TrimEnd('/') + "/search";

        using var request = new HttpRequestMessage(HttpMethod.Post, address)
        {
            Content = new FormUrlEncodedContent(FormOf(query, range.Preset))
        };

        request.Headers.AcceptLanguage.ParseAdd(FallbackLanguage);

        using var client = clients.CreateClient(ClientName);
        var answer = await new ProviderHttp(client).SendAsync<SearXngAnswer>(
            request, ClassifyAsync, cancellationToken);
        // `"results": null` is an answer of another shape, not a search without a hit
        var results = answer.Results
            ?? throw new SearchProviderException(SearchFailureReason.BadResponse, "answered without results");

        var found = results
            .OfType<SearXngResult>()
            .ToList();

        var kind = new SearXngEnginesKind(query.Source, range.Preset, LanguageOf(query));
        _engines.Note(kind, found);
        var hits = found
            .Select(result => HitOf(result, query.Source))
            .ToList();

        return new(hits)
        {
            HasFailedEngines = answer.UnresponsiveEngines is { Count: > 0 },
            DoMostEnginesAnswer = _engines.DoMostAnswer(kind, answer.FailedEngines),
            CountryProblem = CountryProblemOf(query),
            Warnings = range.Warning is { } warning ? [warning] : []
        };
    }

    // SearXNG answers 403 to a format its settings don't name
    private static Task<SearchProviderException?> ClassifyAsync(
        HttpResponseMessage response, CancellationToken cancellationToken) =>
        Task.FromResult(
            (int)response.StatusCode == StatusCodes.Status403Forbidden
                ? new SearchProviderException(
                    SearchFailureReason.BadResponse,
                    "answered 403. Its settings.yml needs `json` among `search.formats`")
                : null);

    private static Dictionary<string, string> FormOf(ProviderQuery query, TimeRangePreset? range)
    {
        var form = new Dictionary<string, string>
        {
            ["q"] = query.Text,
            ["format"] = "json",
            ["categories"] = CategoryOf(query.Source),
            ["pageno"] = query.Page.ToString(CultureInfo.InvariantCulture),
            ["safesearch"] = query.SafeSearch ? "2" : "0"
        };

        if (LanguageOf(query) is { } language) form["language"] = language;
        if (range is { } preset) form["time_range"] = preset.ToString().ToLowerInvariant();

        return form;
    }

    private static string CategoryOf(SearchSource source) =>
        source switch
        {
            SearchSource.News => "news",
            SearchSource.Images => "images",
            _ => "general"
        };

    // A region of its own only with a language: SearXNG has no parameter for the country alone
    private static string? LanguageOf(ProviderQuery query) =>
        query.Language is { } language && query.Country is { } country && !language.Contains('-')
            ? $"{language}-{country.ToUpperInvariant()}"
            : query.Language;

    private static string? CountryProblemOf(ProviderQuery query)
    {
        var hasCountry = query.Country is not { } country
            || LanguageOf(query)?.EndsWith($"-{country}", StringComparison.OrdinalIgnoreCase) is true;
        if (hasCountry) return null;

        return query.Language is null
            ? "SearXNG searches a country only together with a language"
            : "SearXNG took the country of `language`";
    }

    // SearXNG knows the last day, week, month and year, but no days of the calendar
    private (TimeRangePreset? Preset, string? Warning) RangeOf(TimeRange? range)
    {
        if (range is not { From: { } from }) return (range?.Preset, null);

        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var days = today.DayNumber - from.DayNumber;
        TimeRangePreset? preset = days switch
        {
            <= 1 => TimeRangePreset.Day,
            <= 7 => TimeRangePreset.Week,
            <= 31 => TimeRangePreset.Month,
            <= 366 => TimeRangePreset.Year,
            _ => null
        };

        var asked = preset is { } covering
            ? $"the last {covering.ToString().ToLowerInvariant()}"
            : "any time";

        return (preset, $"SearXNG can't search between two dates, so it was asked for {asked}.");
    }

    private static ProviderHit HitOf(SearXngResult result, SearchSource source)
    {
        var (width, height) = SizeOf(result.Resolution);
        var image = source is SearchSource.Images
            ? result.ImageSource
            : FirstOf(result.ImageSource, result.Thumbnail);

        return new ProviderHit(
            Url: result.Url,
            Title: result.Title,
            Description: result.Content,
            Date: result.Date,
            ImageUrl: image,
            ImageWidth: width,
            ImageHeight: height);
    }

    private static string? FirstOf(string? image, string? thumbnail) =>
        string.IsNullOrEmpty(image)
            ? thumbnail
            : image;

    private static (int? Width, int? Height) SizeOf(string? resolution)
    {
        var sides = resolution?.Split(['×', 'x'], StringSplitOptions.TrimEntries);
        if (sides is not [var width, var height]) return (null, null);

        return (SideOf(width), SideOf(height));
    }

    private static int? SideOf(string text) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var side) && side > 0
            ? side
            : null;
}
