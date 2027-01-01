using System.Collections.Concurrent;
using System.Text.Json.Nodes;
using Crawlstone.Engine.Fetch.Chrome;
using Crawlstone.Engine.Search.Providers;
using Crawlstone.Engine.Tests.Infrastructure.Security.Secrets.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Search.Support;

// The app with three providers set up, each answered by the test site, and everything it logs on record
public sealed class SearchingFixture(PostgresServer server) : FixtureBase(server)
{
    public const string Key = "fake-provider-key-0123456789";

    public const int MaxPaidCalls = 3;

    private readonly ConcurrentDictionary<string, RequestDelegate> _searXng = new();

    private readonly ConcurrentDictionary<string, RequestDelegate> _brave = new();

    private readonly ConcurrentDictionary<string, RequestDelegate> _serper = new();

    public FullLog Logs { get; } = new();

    // What SearXNG answers to a query; to any other it answers without a hit
    public void SearXngAnswers(string query, RequestDelegate answer) => _searXng[query] = answer;

    public void BraveAnswers(string query, RequestDelegate answer) => _brave[query] = answer;

    // To any other query Serper answers with an error
    public void SerperAnswers(string query, RequestDelegate answer) => _serper[query] = answer;

    protected override void Configure(IWebHostBuilder builder)
    {
        var loopback = $"http://127.0.0.1:{Site.Port}";
        Site.Host("127.0.0.1")
            .Answer("/search", AnswerSearXngAsync)
            .Answer("/brave/web/search", context => AnswerAsync(_brave, context.Request.Query["q"]!, context))
            .Answer("/brave/news/search", context => AnswerAsync(_brave, context.Request.Query["q"]!, context))
            .Answer("/serper/search", AnswerSerperAsync);

        builder.UseSetting(ChromeOptions.EnvironmentVariable, TestChrome.Path);
        builder.UseSetting("SearXng:BaseUrl", loopback);
        builder.UseSetting("Brave:ApiKey", Key);
        builder.UseSetting("Serper:ApiKey", Key);
        builder.UseSetting("Search:MaxPaidCalls", $"{MaxPaidCalls}");
        builder.ConfigureServices(services =>
        {
            Logs.Register(services);
            services.Configure<SearchEndpoints>(endpoints =>
            {
                endpoints.Brave = new($"{loopback}/brave/");
                endpoints.Serper = new($"{loopback}/serper/");
            });
        });
    }

    private async Task AnswerSearXngAsync(HttpContext context)
    {
        var form = await context.Request.ReadFormAsync(context.RequestAborted);
        await AnswerAsync(_searXng, form["q"]!, context);
    }

    private async Task AnswerSerperAsync(HttpContext context)
    {
        var body = await JsonNode.ParseAsync(context.Request.Body, cancellationToken: context.RequestAborted);
        var query = body!["q"]!.GetValue<string>();
        var answer = _serper.GetValueOrDefault(query, SiteAnswers.Status(StatusCodes.Status500InternalServerError));
        await answer(context);
    }

    private static Task AnswerAsync(
        ConcurrentDictionary<string, RequestDelegate> answers, string query, HttpContext context) =>
        answers.TryGetValue(query, out var answer)
            ? answer(context)
            : ProviderAnswers.SearXng()(context);
}
