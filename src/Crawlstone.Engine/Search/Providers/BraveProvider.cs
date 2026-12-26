using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using Crawlstone.Engine.Search.Options;
using Crawlstone.Engine.Search.Requests;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Search.Providers;

// Brave's Search API (api-dashboard.search.brave.com), tested on the shapes of its reference
internal sealed class BraveProvider(
    IHttpClientFactory clients, IOptionsMonitor<BraveOptions> options, IOptions<SearchEndpoints> endpoints)
    : ISearchProvider
{
    public const string ClientName = "Crawlstone.Search.Brave";

    // The largest page of each kind, and the last one Brave serves
    private const int MaxWebCount = 20;

    private const int MaxNewsCount = 50;

    private const int MaxImageCount = 200;

    private const int MaxOffset = 9;

    public SearchProviderKind Kind => SearchProviderKind.Brave;

    public bool IsConfigured => Key.Length > 0;

    public IReadOnlySet<SearchSource> Sources { get; } =
        new HashSet<SearchSource> { SearchSource.Web, SearchSource.News, SearchSource.Images };

    private string Key => options.CurrentValue.ApiKey.Trim();

    public async Task<ProviderResult> SearchAsync(ProviderQuery query, CancellationToken cancellationToken)
    {
        var isImages = query.Source is SearchSource.Images;
        var offset = query.Page - 1;

        // Images come in one piece
        if (offset > MaxOffset || (isImages && offset > 0)) return new([]);

        using var request = new HttpRequestMessage(HttpMethod.Get, AddressOf(query));
        request.Headers.Add("X-Subscription-Token", Key);
        request.Headers.Add("Accept", "application/json");

        using var client = clients.CreateClient(ClientName);
        var answer = await new ProviderHttp(client).SendAsync<BraveAnswer>(
            request, ClassifyAsync, cancellationToken);
        var results = query.Source is SearchSource.Web
            ? answer.Web?.Results
            : answer.Results;

        // Without a web hit there is no `web` at all, so the type tells an answer from a stray JSON
        if (results is null && answer.Type is null)
            throw new SearchProviderException(SearchFailureReason.BadResponse, "answered without results");

        return new([.. (results ?? []).OfType<BraveResult>().Select(result => HitOf(result, query.Source))])
        {
            CountryProblem = CountryProblemOf(query.Country),
            Warnings = WarningsOf(query.Language)
        };
    }

    private static string? CountryProblemOf(string? country) =>
        country is not null && BraveLocales.CountryOf(country) is null
            ? $"Brave does not search by the country `{country}`"
            : null;

    // Without the name of a parameter: a caller of `/v2` sent a country alone
    private static IReadOnlyList<string> WarningsOf(string? language) =>
        language is not null && BraveLocales.LanguageOf(language) is null
            ? [$"Brave does not search in the language `{language}`, so it had no effect."]
            : [];

    private Uri AddressOf(ProviderQuery query)
    {
        var parameters = new Dictionary<string, string?>
        {
            ["q"] = query.Text,
            ["count"] = CountOf(query).ToString(CultureInfo.InvariantCulture),
            ["safesearch"] = SafeSearchOf(query),
            ["country"] = BraveLocales.CountryOf(query.Country),
            ["search_lang"] = BraveLocales.LanguageOf(query.Language)
        };

        // Images know no freshness, offset or text decorations
        if (query.Source is not SearchSource.Images)
        {
            parameters["offset"] = (query.Page - 1).ToString(CultureInfo.InvariantCulture);
            parameters["freshness"] = FreshnessOf(query.TimeRange);
        }

        if (query.Source is SearchSource.Web) parameters["text_decorations"] = "false";

        var path = $"{PathOf(query.Source)}/search";
        var address = new Uri(endpoints.Value.Brave, path).AbsoluteUri;

        return new Uri(QueryHelpers.AddQueryString(address, parameters.Where(pair => pair.Value is not null)));
    }

    private static string PathOf(SearchSource source) =>
        source switch
        {
            SearchSource.News => "news",
            SearchSource.Images => "images",
            _ => "web"
        };

    private static int CountOf(ProviderQuery query) =>
        query.Source switch
        {
            SearchSource.News => Math.Min(query.Count, MaxNewsCount),
            SearchSource.Images => Math.Min(query.Count, MaxImageCount),
            _ => Math.Min(query.Count, MaxWebCount)
        };

    // Images have no middle way
    private static string SafeSearchOf(ProviderQuery query)
    {
        if (query.SafeSearch) return "strict";

        return query.Source is SearchSource.Images
            ? "off"
            : "moderate";
    }

    private static string? FreshnessOf(TimeRange? range) =>
        range switch
        {
            null => null,
            { Preset: TimeRangePreset.Day } => "pd",
            { Preset: TimeRangePreset.Week } => "pw",
            { Preset: TimeRangePreset.Month } => "pm",
            { Preset: TimeRangePreset.Year } => "py",
            _ => string.Create(CultureInfo.InvariantCulture, $"{range.From:yyyy-MM-dd}to{range.To:yyyy-MM-dd}")
        };

    private static ProviderHit HitOf(BraveResult result, SearchSource source)
    {
        var image = source is SearchSource.Images
            ? result.Properties?.Url ?? result.Thumbnail?.Source
            : result.Thumbnail?.Source;

        return new ProviderHit(
            Url: result.Url,
            Title: MarkupText.PlainOf(result.Title),
            Description: MarkupText.PlainOf(result.Description),
            Date: result.PageAge ?? result.Age,
            ImageUrl: image,
            ImageWidth: result.Properties?.Width,
            ImageHeight: result.Properties?.Height);
    }

    // A refused key answers 422 like a bad parameter; the code tells them apart
    private static async Task<SearchProviderException?> ClassifyAsync(
        HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var code = await FindErrorCodeAsync(response, cancellationToken);

        return code is "SUBSCRIPTION_TOKEN_INVALID" or "SUBSCRIPTION_NOT_FOUND"
            ? new(SearchFailureReason.Unauthorized, "refused the API key")
            : null;
    }

    private static async Task<string?> FindErrorCodeAsync(
        HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            var body = await response.Content.ReadFromJsonAsync<BraveError>(cancellationToken);
            return body?.Error?.Code;
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException)
        {
            // An error page that is no JSON says no more than its status
            return null;
        }
    }
}
