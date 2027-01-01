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

    public bool IsPaid => true;

    public bool IsConfigured => Key.Length > 0;

    public IReadOnlySet<SearchSource> Sources { get; } =
        new HashSet<SearchSource> { SearchSource.Web, SearchSource.News, SearchSource.Images };

    private string Key => options.CurrentValue.ApiKey.Trim();

    // Its reference names no answer to an unknown place
    public Task<ProviderResult> SearchAsync(ProviderQuery query, CancellationToken cancellationToken) =>
        PlaceRetry.AskAsync(query, asked => AskAsync(asked, cancellationToken));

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
            Language = GoogleTerms.LanguageOf(query.Language),
            Location = query.Location,
            TimeFilter = GoogleTerms.TimeFilterOf(query.TimeRange),
            Safe = query.SafeSearch ? "active" : null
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
