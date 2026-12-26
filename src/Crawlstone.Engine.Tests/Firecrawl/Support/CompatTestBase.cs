using System.Text.Json.Nodes;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Firecrawl.Endpoints;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Crawlstone.Engine.Tests.Scrape.Support;

namespace Crawlstone.Engine.Tests.Firecrawl.Support;

public abstract class CompatTestBase(ScrapingFixture fixture) : ScrapingTestBase(fixture)
{
    private IssuedApiKey? _key;

    protected async Task<IScenarioResult> PostAsync(string body, int status, string contentType = "application/json")
    {
        var key = _key ??= await IssueKeyAsync();

        return await Host.Scenario(scenario =>
        {
            scenario.Post.Text(body).ToUrl(PostCompatScrapeEndpoint.Route);
            scenario.WithBearer(key.Secret);
            scenario.WithRequestHeader("content-type", contentType);
            scenario.StatusCodeShouldBe(status);
        });
    }

    protected async Task<IScenarioResult> GetAsync(string url)
    {
        var key = _key ??= await IssueKeyAsync();

        return await Host.Scenario(scenario =>
        {
            scenario.Get.Url(url);
            scenario.WithBearer(key.Secret);
        });
    }

    protected static JsonNode Body(IScenarioResult result) => JsonNode.Parse(result.ReadAsText())!;
}
