using System.Text.Json.Nodes;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Scrape.Results;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Crawlstone.Engine.Tests.Jobs.Support;

namespace Crawlstone.Engine.Tests.Firecrawl.Support;

public abstract class CompatJobsTestBase(JobsFixture fixture) : JobsTestBase(fixture), IDisposable
{
    private readonly List<HeldPages> _held = [];

    protected const string Crawls = "/v2/crawl";

    protected const string Batches = "/v2/batch/scrape";

    protected Task<IScenarioResult> StartAsync(
        string route, object body, IssuedApiKey key, int status = 200, string? idempotencyKey = null) =>
        Host.Scenario(scenario =>
        {
            scenario.Post.Json(body).ToUrl(route);
            scenario.WithBearer(key.Secret);
            if (idempotencyKey is not null) scenario.WithRequestHeader("x-idempotency-key", idempotencyKey);
            scenario.StatusCodeShouldBe(status);
        });

    protected async Task<Guid> StartedAsync(string route, object body, IssuedApiKey key)
    {
        var result = await StartAsync(route, body, key);
        return IdOf(result);
    }

    // Started and at its end
    protected async Task<Guid> EndedAsync(string route, object body, IssuedApiKey key)
    {
        var id = await StartedAsync(route, body, key);
        await WaitForEndAsync(id);

        return id;
    }

    protected Task<IScenarioResult> GetAsync(string url, IssuedApiKey key, int status = 200) =>
        Host.Scenario(scenario =>
        {
            scenario.Get.Url(url);
            scenario.WithBearer(key.Secret);
            scenario.StatusCodeShouldBe(status);
        });

    protected Task<IScenarioResult> DeleteAsync(string url, IssuedApiKey key, int status = 200) =>
        Host.Scenario(scenario =>
        {
            scenario.Delete.Url(url);
            scenario.WithBearer(key.Secret);
            scenario.StatusCodeShouldBe(status);
        });

    // Its pages come when the test ends, or they would keep the workers of the next one
    protected ScriptedSite HeldSite()
    {
        var held = new HeldPages(expected: 1);
        _held.Add(held);

        var site = NewSite();
        site.Answer = held.AnswerAsync;

        return site;
    }

    protected static Func<ScrapeRequest, CancellationToken, Task<ScrapeResult>> FailOn(string path, ErrorCode code) =>
        (request, _) => request.Url.AbsolutePath == path
            ? throw new CrawlstoneException(new CrawlstoneError(code, "Broken on purpose."))
            : Task.FromResult(ScriptedSite.PageOf(request.Url));

    protected static Guid IdOf(IScenarioResult result) => Body(result)["id"]!.GetValue<Guid>();

    protected static IReadOnlyList<string> MembersOf(IScenarioResult result) =>
        [.. Body(result).AsObject().Select(member => member.Key)];

    protected static IReadOnlyList<string> SourcesOf(IScenarioResult result) =>
        [.. Body(result)["data"]!.AsArray().Select(SourceOf)];

    protected static string SourceOf(JsonNode? document) => document!["metadata"]!["sourceURL"]!.GetValue<string>();

    public void Dispose()
    {
        foreach (var held in _held) held.Open();
        GC.SuppressFinalize(this);
    }
}
