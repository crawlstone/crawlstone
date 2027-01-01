using System.Net.Http.Headers;
using System.Net.Http.Json;
using Crawlstone.Engine.Search.Options;
using Crawlstone.Engine.Search.Requests;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Search.Providers;

// Litescrape's API (litescrape.com), which answers with Google's results, tested on the shapes of its reference
internal sealed class LitescrapeProvider(
    IHttpClientFactory clients, IOptionsMonitor<LitescrapeOptions> options, IOptions<SearchEndpoints> endpoints)
    : ISearchProvider
{
    public const string ClientName = "Crawlstone.Search.Litescrape";

    // A page of Google has ten hits, whatever is asked for; only images come in larger pages
    private const int PageSize = 10;

    // It gives up, and bills nothing, before a call's ten seconds are over
    private const string Timeout = "timeout=9";

    public SearchProviderKind Kind => SearchProviderKind.Litescrape;

    public bool IsPaid => true;

    public bool IsConfigured => Key.Length > 0;

    public IReadOnlySet<SearchSource> Sources { get; } =
        new HashSet<SearchSource> { SearchSource.Web, SearchSource.News, SearchSource.Images };

    private string Key => options.CurrentValue.ApiKey.Trim();

    public Task<ProviderResult> SearchAsync(ProviderQuery query, CancellationToken cancellationToken) =>
        // Images know no place, so a refused query is not worth a second try
        query.Source is SearchSource.Images
            ? AskAsync(query, cancellationToken)
            : PlaceRetry.AskAsync(query, asked => AskAsync(asked, cancellationToken));

    private async Task<ProviderResult> AskAsync(ProviderQuery query, CancellationToken cancellationToken)
    {
        var isImages = query.Source is SearchSource.Images;
        var address = new Uri(endpoints.Value.Litescrape, $"{(isImages ? "images" : "search")}?{Timeout}");
        using var request = new HttpRequestMessage(HttpMethod.Post, address)
        {
            Content = JsonContent.Create(isImages ? ImagesOf(query) : PagesOf(query))
        };

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Key);

        using var client = clients.CreateClient(ClientName);
        var answer = await new ProviderHttp(client).SendAsync<LitescrapeAnswer>(
            request, ProviderHttp.NothingSpecial, cancellationToken);

        var found = query.Source switch
        {
            SearchSource.News => answer.News,
            SearchSource.Images => answer.Images,
            _ => answer.Organic
        };

        var results = (found ?? []).OfType<LitescrapeResult>().ToList();
        // No search without a hit: the next provider may have addresses
        if (results.Count > 0 && results.All(result => IsGoogleRedirect(result.Link)))
            throw new SearchProviderException(SearchFailureReason.BadResponse, "answered without addresses");

        return new([.. results.Select(HitOf)])
        {
            SearchedAtLocation = query.Location is not null && !isImages
        };
    }

    private static LitescrapeRequest PagesOf(ProviderQuery query) =>
        RequestOf(query) with
        {
            Count = PageSize,
            Start = (query.Page - 1) * PageSize,
            Location = query.Location,
            Vertical = query.Source is SearchSource.News ? "nws" : null,
            // Without it Google's own AI answer is waited for
            IsFast = true
        };

    private static LitescrapeRequest ImagesOf(ProviderQuery query) =>
        RequestOf(query) with
        {
            Count = query.Count,
            Start = (query.Page - 1) * query.Count
        };

    private static LitescrapeRequest RequestOf(ProviderQuery query) =>
        new()
        {
            Query = query.Text,
            Country = query.Country?.ToLowerInvariant(),
            Language = GoogleTerms.LanguageOf(query.Language),
            TimeFilter = GoogleTerms.TimeFilterOf(query.TimeRange),
            Safe = query.SafeSearch ? "active" : null
        };

    private static ProviderHit HitOf(LitescrapeResult result) =>
        new(
            Url: IsGoogleRedirect(result.Link) ? null : result.Link,
            Title: MarkupText.PlainOf(result.Title),
            Description: MarkupText.PlainOf(result.Snippet),
            Date: result.Date,
            ImageUrl: result.Original ?? result.Thumbnail,
            ImageWidth: result.OriginalWidth,
            ImageHeight: result.OriginalHeight);

    // Some hits come without their address, which takes another and slower call to resolve
    private static bool IsGoogleRedirect(string? link) =>
        link?.StartsWith("https://www.google.com/goto", StringComparison.OrdinalIgnoreCase) is true;
}
