using System.Globalization;
using System.Net.Http.Json;
using Crawlstone.Engine.Search.Options;
using Crawlstone.Engine.Search.Requests;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Search.Providers;

// Serper's API (serper.dev), tested on shapes of a third party's description of it
internal sealed class SerperProvider(
    IHttpClientFactory clients, IOptionsMonitor<SerperOptions> options, IOptions<SearchEndpoints> endpoints)
    : ISearchProvider
{
    public const string ClientName = "Crawlstone.Search.Serper";

    private const int MaxCount = 100;

    public SearchProviderKind Kind => SearchProviderKind.Serper;

    public bool IsConfigured => Key.Length > 0;

    public IReadOnlySet<SearchSource> Sources { get; } =
        new HashSet<SearchSource> { SearchSource.Web, SearchSource.News, SearchSource.Images };

    private string Key => options.CurrentValue.ApiKey.Trim();

    public async Task<ProviderResult> SearchAsync(ProviderQuery query, CancellationToken cancellationToken)
    {
        try
        {
            return await AskAsync(query, cancellationToken);
        }
        catch (SearchProviderException failure)
            when (failure.IsRefusedQuery && query is { Location: not null, Page: 1 })
        {
            // Its reference names no answer to an unknown place. Further pages are asked only of a known one
            var withoutLocation = query with
            {
                Location = null
            };

            return await AskAsync(withoutLocation, cancellationToken);
        }
    }

    private async Task<ProviderResult> AskAsync(ProviderQuery query, CancellationToken cancellationToken)
    {
        var address = new Uri(endpoints.Value.Serper, PathOf(query.Source));
        using var request = new HttpRequestMessage(HttpMethod.Post, address)
        {
            Content = JsonContent.Create(BodyOf(query))
        };

        request.Headers.Add("X-API-KEY", Key);

        using var client = clients.CreateClient(ClientName);
        var answer = await new ProviderHttp(client).SendAsync<SerperAnswer>(
            request, ProviderHttp.NothingSpecial, cancellationToken);

        var results = query.Source switch
        {
            SearchSource.News => answer.News,
            SearchSource.Images => answer.Images,
            _ => answer.Organic
        };

        return new([.. (results ?? []).OfType<SerperResult>().Select(HitOf)])
        {
            SearchedAtLocation = query.Location is not null,
            Warnings = query.SafeSearch
                ? ["Serper promises no safe search, so results may not be filtered."]
                : []
        };
    }

    private static string PathOf(SearchSource source) =>
        source switch
        {
            SearchSource.News => "news",
            SearchSource.Images => "images",
            _ => "search"
        };

    private static SerperRequest BodyOf(ProviderQuery query) =>
        new()
        {
            Query = query.Text,
            Count = Math.Min(query.Count, MaxCount),
            Page = query.Page,
            Country = query.Country?.ToLowerInvariant(),
            Language = LanguageOf(query.Language),
            Location = query.Location,
            TimeFilter = TimeFilterOf(query.TimeRange),
            Safe = query.SafeSearch ? "active" : null
        };

    // Google lists these two under other codes than SearXNG and Brave
    private static string? LanguageOf(string? language) =>
        language?.ToLowerInvariant() switch
        {
            "nb" => "no",
            "zh" => "zh-cn",
            var other => other
        };

    private static string? TimeFilterOf(TimeRange? range) =>
        range switch
        {
            null => null,
            { Preset: TimeRangePreset.Day } => "qdr:d",
            { Preset: TimeRangePreset.Week } => "qdr:w",
            { Preset: TimeRangePreset.Month } => "qdr:m",
            { Preset: TimeRangePreset.Year } => "qdr:y",
            _ => string.Create(
                CultureInfo.InvariantCulture, $"cdr:1,cd_min:{range.From:MM/dd/yyyy},cd_max:{range.To:MM/dd/yyyy}")
        };

    private static ProviderHit HitOf(SerperResult result) =>
        new(
            Url: result.Link,
            Title: MarkupText.PlainOf(result.Title),
            Description: MarkupText.PlainOf(result.Snippet),
            Date: result.Date,
            ImageUrl: result.ImageUrl,
            ImageWidth: result.ImageWidth,
            ImageHeight: result.ImageHeight);
}
