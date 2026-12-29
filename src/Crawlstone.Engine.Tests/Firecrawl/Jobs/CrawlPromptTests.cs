using System.Text.Json.Nodes;
using Crawlstone.Engine.ApiKeys;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Firecrawl.Endpoints;
using Crawlstone.Engine.Jobs.Projections;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Map.Requests;
using Crawlstone.Engine.Tests.Activity.Support;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Crawlstone.Engine.Tests.Extraction.Support;
using Crawlstone.Engine.Tests.Infrastructure.Errors.Support;
using Crawlstone.Engine.Tests.Jobs.Support;
using Crawlstone.Engine.Tests.Scrape.Support;
using Marten;

namespace Crawlstone.Engine.Tests.Firecrawl.Jobs;

public class CrawlPromptTests(ModelFixture fixture) : ModelJobsTestBase(fixture), IClassFixture<ModelFixture>
{
    private const string Options =
        """
        {
          "includePaths": ["/blog/.*"], "excludePaths": null, "maxDiscoveryDepth": null, "limit": 5,
          "crawlEntireDomain": true, "allowSubdomains": null, "allowExternalLinks": null, "sitemap": "skip",
          "ignoreQueryParameters": null
        }
        """;

    private const string Wish = "Only the blog, five pages.";

    private IssuedApiKey? _key;

    [Fact]
    public async Task Given_A_Prompt_The_Model_Makes_The_Options_And_Explicit_Ones_Win()
    {
        // Arrange
        Planner.Says(Options);

        // Act
        var result = await PostAsync(PostCompatCrawlEndpoint.Route, new { url = Start, prompt = Wish, limit = 2 });
        var request = await RequestOfAsync(Body(result)["id"]!.GetValue<Guid>());
        var record = await Host.WaitForRecordAsync(result.RequestId, Ct);

        // Assert
        Planner.Calls[0].Instructions.Should().Contain(Wish);
        request.IncludePaths.Should().Equal("/blog/.*");
        request.EntireDomain.Should().BeTrue();
        request.Sitemap.Should().Be(SitemapMode.Skip);
        request.Limit.Should().Be(2);

        var generated = Body(result)["promptGeneratedOptions"]!.AsObject();
        generated.Select(option => option.Key).Should().BeEquivalentTo(
            "includePaths", "limit", "crawlEntireDomain", "sitemap");
        generated["limit"]!.GetValue<int>().Should().Be(5);
        Body(result)["finalCrawlerOptions"]!["limit"]!.GetValue<int>().Should().Be(2);
        Body(result)["finalCrawlerOptions"]!["allowSubdomains"]!.GetValue<bool>().Should().BeFalse();
        record.Tokens!.Input.Should().Be(100);
    }

    [Fact]
    public async Task Given_A_Pattern_Of_The_Model_That_Is_None_No_Crawl_Starts()
    {
        // Arrange
        Planner.Says(Options.Replace("/blog/.*", "("));

        // Act
        var result = await PostAsync(PostCompatCrawlEndpoint.Route, new { url = Start, prompt = Wish }, 422);

        // Assert
        result.Assert.CompatError("UNPROCESSABLE");
    }

    [Fact]
    public async Task Given_A_Preview_The_Options_Come_Without_A_Crawl()
    {
        // Arrange
        Planner.Says(Options);

        // Act
        var result = await PostAsync(PostParamsPreviewEndpoint.Route, new { url = Start, prompt = Wish });

        // Assert
        Body(result)["success"]!.GetValue<bool>().Should().BeTrue();
        Body(result)["data"]!["url"]!.GetValue<string>().Should().Be(Start);
        Body(result)["data"]!["includePaths"]!.AsArray().GetValues<string>().Should().Equal("/blog/.*");
        Body(result)["warnings"]!.AsArray().Should().ContainSingle();
        Body(result)["replacement"]!.GetValue<string>().Should().Be("/v2/crawl");
    }

    [Fact]
    public async Task Given_A_Preview_Without_A_Prompt_It_Is_Refused()
    {
        // Act
        var result = await PostAsync(PostParamsPreviewEndpoint.Route, new { url = Start }, 400);

        // Assert
        result.Assert.CompatRefusal("prompt");
    }

    [Fact]
    public async Task Given_A_Prompt_Beyond_Its_Limit_It_Is_Refused()
    {
        // Act
        var result = await PostAsync(
            PostCompatCrawlEndpoint.Route, new { url = Start, prompt = new string('x', 10_001) }, 400);

        // Assert
        result.Assert.CompatRefusal("prompt");
    }

    [Theory]
    [InlineData("""{"scrapeOptions":{"formats":["nothing"]}}""")]
    [InlineData("""{"webhook":"ftp://hook.test/"}""")]
    [InlineData("""{"limit":0}""")]
    public async Task Given_A_Request_That_Is_Refused_Anyway_The_Model_Is_Not_Asked(string options)
    {
        // Arrange
        Planner.Says(Options);
        var body = JsonNode.Parse(options)!;
        body["url"] = Start;
        body["prompt"] = Wish;

        // Act
        await PostAsync(PostCompatCrawlEndpoint.Route, body, 400);

        // Assert
        Planner.Calls.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Repeated_Start_The_Answer_Has_The_Options_Of_The_First_Without_The_Model()
    {
        // Arrange
        var body = new { url = Start, prompt = Wish };
        Planner.Says(Options);
        var first = await PostAsync(PostCompatCrawlEndpoint.Route, body);
        Planner.Says(Options.Replace("5", "7"));

        // Act
        var repeated = await PostAsync(PostCompatCrawlEndpoint.Route, body);

        // Assert
        Planner.Calls.Should().ContainSingle();
        Body(repeated)["id"]!.GetValue<Guid>().Should().Be(Body(first)["id"]!.GetValue<Guid>());
        Body(repeated)["promptGeneratedOptions"].Should().BeNull();
        Body(repeated)["finalCrawlerOptions"]!.ToJsonString()
            .Should().Be(Body(first)["finalCrawlerOptions"]!.ToJsonString());
    }

    // The scripted model of a test is found by a text in what it reads, here the start address
    private string Path => Data.Of<JobsTestData>().IdempotencyKey;

    private string Start => $"https://crawl.test/{Path}";

    private ScriptedChatClient Planner => ((ModelFixture)Fixture).ModelFor(Path);

    private async Task<IScenarioResult> PostAsync(string route, object body, int status = 200)
    {
        var issued = _key ??= await Service<ApiKeyAdministration>()
            .IssueAsync(new IssueApiKey(Data.Of<JobsTestData>().KeyName), Member, Ct);

        return await Host.Scenario(scenario =>
        {
            scenario.Post.Json(body).ToUrl(route);
            scenario.WithBearer(issued.Secret);
            scenario.StatusCodeShouldBe(status);
        });
    }

    private async Task<CrawlRequest> RequestOfAsync(Guid id)
    {
        await using var session = NewSession();
        var job = await session.LoadAsync<Job>(id, Ct);

        return Service<JobRequests>().Open<CrawlRequest>(job!);
    }

    private static JsonNode Body(IScenarioResult result) => JsonNode.Parse(result.ReadAsText())!;
}
