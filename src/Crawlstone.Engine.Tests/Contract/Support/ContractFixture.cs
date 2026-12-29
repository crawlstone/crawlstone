using System.Collections.Concurrent;
using System.Text.Json;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Contract.Support;

public sealed class ContractFixture(PostgresServer server) : FixtureBase(server)
{
    public const string Summary = "Eine Preisliste.";

    // Of the prompt of a crawl
    private const string CrawlOptions =
        """
        {
          "includePaths": null, "excludePaths": null, "maxDiscoveryDepth": null, "limit": 1, "crawlEntireDomain": null,
          "allowSubdomains": null, "allowExternalLinks": null, "sitemap": null, "ignoreQueryParameters": null
        }
        """;

    private readonly ConcurrentDictionary<string, object[]> _hits = new();

    // On which the limit of a fetch passes
    public FakeTimeProvider FetchTime { get; } = new();

    // What the SearXNG stand-in finds for a query; for any other it finds nothing
    public void SearchFinds(string query, params object[] hits) => _hits[query] = hits;

    protected override void Configure(IWebHostBuilder builder)
    {
        base.Configure(builder);
        Site.Host("127.0.0.1")
            .Answer("/search", AnswerSearchAsync)
            .Answer("/v1/chat/completions", AnswerChatAsync);
        builder.ConfigureServices(services => services.AddFetcherOn(FetchTime));
        builder.UseSetting("CHROME_PATH", TestChrome.Path);
        builder.UseSetting(
            "SearXng:BaseUrl", $"http://127.0.0.1:{Site.Port}");
        builder.UseSetting("Llm:BaseUrl", $"http://127.0.0.1:{Site.Port}/v1");
        builder.UseSetting("Llm:Model", "stand-in");
    }

    // A model that finds the same price on every page, or sums it up, and wants one page of each crawl
    private static async Task AnswerChatAsync(HttpContext context)
    {
        var asked = await JsonSerializer.DeserializeAsync<JsonElement>(
            context.Request.Body, cancellationToken: context.RequestAborted);
        var isJson = asked.TryGetProperty("response_format", out var format)
            && format.GetProperty("type").GetString() is not "text";
        var isCrawl = isJson && format.GetRawText().Contains("crawlEntireDomain");
        var json = isCrawl ? CrawlOptions : """{"price":12}""";
        var message = new { role = "assistant", content = isJson ? json : Summary };
        var choice = new { index = 0, finish_reason = "stop", message };
        var answer = JsonSerializer.Serialize(new { id = "1", created = 1, model = "stand-in", choices = new[] { choice } });

        await SiteAnswers.Text(answer, "application/json")(context);
    }

    private async Task AnswerSearchAsync(HttpContext context)
    {
        var form = await context.Request.ReadFormAsync(context.RequestAborted);
        var found = _hits.GetValueOrDefault(form["q"]!) ?? [];
        var answer = JsonSerializer.Serialize(new { results = found });
        await SiteAnswers.Text(answer, "application/json")(context);
    }
}
