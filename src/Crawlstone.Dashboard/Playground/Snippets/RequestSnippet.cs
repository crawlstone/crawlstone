using System.Globalization;
using Crawlstone.Engine.Jobs.Endpoints;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Scrape.Endpoints;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Search.Endpoints;
using Crawlstone.Engine.Search.Requests;

namespace Crawlstone.Dashboard.Playground.Snippets;

/// <summary>
/// A request as code somebody can run against this Crawlstone, with a placeholder in place of the key.
/// </summary>
/// <param name="Address">The URL of the API endpoint.</param>
/// <param name="Json">The request body as JSON.</param>
/// <param name="TimeoutMs">The timeout the request asks for, in milliseconds.</param>
public sealed record RequestSnippet(Uri Address, string Json, int TimeoutMs)
{
    /// <summary>
    /// What stands in the code where the API key belongs.
    /// </summary>
    public const string KeyPlaceholder = "YOUR_API_KEY";

    // The answer still has to arrive after the page's own time is up
    private const int GraceSeconds = 10;

    public static RequestSnippet Of(ScrapeRequest request, Uri crawlstone) =>
        new(new Uri(crawlstone, PostScrapeEndpoint.Route), RequestJson.Of(request), request.Request.TimeoutMs);

    public static RequestSnippet Of(SearchRequest request, Uri crawlstone) =>
        new(new Uri(crawlstone, PostSearchEndpoint.Route), RequestJson.Of(request), request.TimeoutMs);

    // The answer comes as soon as the crawl has started, not with its pages
    public static RequestSnippet Of(CrawlRequest request, Uri crawlstone) =>
        new(new Uri(crawlstone, PostCrawlEndpoint.Route), RequestJson.Of(request), TimeoutMs: 0);

    /// <summary>
    /// The request as a curl command.
    /// </summary>
    public string Curl =>
        $"""
        curl -X POST {Quoted(Address.AbsoluteUri)} \
          -H 'Authorization: Bearer {KeyPlaceholder}' \
          -H 'Content-Type: application/json' \
          -d {Quoted(Json)}
        """;

    /// <summary>
    /// The request as C# code.
    /// </summary>
    public string CSharp
    {
        get
        {
            var quotes = new string('"', Math.Max(3, LongestQuoteRun(Json) + 1));
            var seconds = ((TimeoutMs / 1_000) + GraceSeconds).ToString(CultureInfo.InvariantCulture);

            return $$"""
                using System.Text;

                using var http = new HttpClient { Timeout = TimeSpan.FromSeconds({{seconds}}) };
                http.DefaultRequestHeaders.Authorization = new("Bearer", "{{KeyPlaceholder}}");

                const string body = {{quotes}}
                {{Json}}
                {{quotes}};

                using var content = new StringContent(body, Encoding.UTF8, "application/json");
                using var response = await http.PostAsync("{{Address.AbsoluteUri}}", content);
                Console.WriteLine(await response.Content.ReadAsStringAsync());
                """;
        }
    }

    // A shell takes everything between single quotes as it stands, except a single quote
    private static string Quoted(string text) => $"'{text.Replace("'", @"'\''", StringComparison.Ordinal)}'";

    private static int LongestQuoteRun(string text)
    {
        var (longest, run) = (0, 0);
        foreach (var character in text)
        {
            run = character == '"' ? run + 1 : 0;
            longest = Math.Max(longest, run);
        }

        return longest;
    }
}
