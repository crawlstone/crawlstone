using Flint.Features.Activity;
using Flint.Features.ApiKeys;
using Flint.Features.Jobs;
using Flint.Tests.Features.Activity.Support;
using Flint.Tests.Features.ApiKeys.Support;
using Flint.Tests.Features.Jobs.Support;

namespace Flint.Tests.Features.Jobs;

public class PostCrawlEndpointTests(JobsFixture fixture) : JobsTestBase(fixture)
{
    [Fact]
    public async Task Starts_A_Job_And_Says_Where_It_Is()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var site = NewSite().Links(("/", ["/a"]));

        // Act
        var result = await PostAsync(new { url = $"{site.Host}/#top" }, key, 202);
        var id = Body(result)["id"]!.GetValue<Guid>();
        var job = await WaitForEndAsync(id);

        // Assert
        Body(result)["kind"]!.GetValue<string>().Should().Be("crawl");
        Body(result)["url"]!.GetValue<string>().Should().Be(site.Url("/"));
        Body(result)["status"]!.GetValue<string>().Should().Be("running");
        result.Context.Response.Headers.Location.ToString().Should().Be($"/api/v1/jobs/{id}");
        job.Completed.Should().Be(2);
    }

    [Fact]
    public async Task Records_The_Call_Without_Its_Secrets()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var site = NewSite();
        var headers = new Dictionary<string, string>
        {
            ["Cookie"] = Job.Secret
        };

        // Act
        var result = await PostAsync(new { url = site.Url("/"), scrape = new { request = new { headers } } }, key, 202);
        var record = await Host.WaitForRecordAsync(result.RequestId, Ct);

        // Assert
        record.Kind.Should().Be(RequestKind.Crawl);
        record.Outcome.Should().Be(RequestOutcome.Succeeded);
        record.Host.Should().Be(site.Host);
        record.Options.Should().Contain("Cookie");
        record.Options.Should().NotContain(Job.Secret);
    }

    [Fact]
    public async Task Given_The_Same_Idempotency_Key_There_Is_One_Crawl()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var site = NewSite();
        var body = new { url = site.Url("/") };

        // Act
        var first = await PostAsync(body, key, 202, Job.IdempotencyKey);
        var second = await PostAsync(body, key, 202, Job.IdempotencyKey);
        await PostAsync(new { url = site.Url("/a") }, key, 409, Job.IdempotencyKey);
        await WaitForEndAsync(Body(first)["id"]!.GetValue<Guid>());

        // Assert
        site.Visits.Should().ContainSingle();
        Body(second)["id"]!.GetValue<Guid>().Should().Be(Body(first)["id"]!.GetValue<Guid>());
    }

    [Theory]
    [InlineData("""{ "url": "/a" }""", "url")]
    [InlineData("""{ "url": "https://anna:word@shop.example/" }""", "url")]
    [InlineData("""{ "url": "https://shop.example/", "limit": 0 }""", "limit")]
    [InlineData("""{ "url": "https://shop.example/", "limit": 10001 }""", "limit")]
    [InlineData("""{ "url": "https://shop.example/", "maxDepth": -1 }""", "maxDepth")]
    [InlineData("""{ "url": "https://shop.example/", "delayMs": -1 }""", "delayMs")]
    [InlineData("""{ "url": "https://shop.example/", "concurrency": 0 }""", "concurrency")]
    [InlineData("""{ "url": "https://shop.example/", "includePaths": ["/a", "("] }""", "includePaths[1]")]
    [InlineData("""{ "url": "https://shop.example/", "excludePaths": [null] }""", "excludePaths[0]")]
    [InlineData("""{ "url": "https://shop.example/", "scrape": { "formats": [] } }""", "scrape.formats")]
    public async Task Given_A_Broken_Rule_The_Answer_Names_The_Field(string body, string field)
    {
        // Act
        var result = await PostTextAsync(body, 400);

        // Assert
        Body(result)["code"]!.GetValue<string>().Should().Be("invalid_request");
        Body(result)["errors"]!.AsObject().Should().ContainKey(field);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("""{ "url": null }""")]
    [InlineData("""{ "url": "https://shop.example/", "includePaths": null }""")]
    [InlineData("""{ "url": "https://shop.example/", "sitemap": "sometimes" }""")]
    public async Task Given_A_Body_That_Is_No_Crawl_It_Is_Refused(string body)
    {
        // Act
        var result = await PostTextAsync(body, 400);

        // Assert
        Body(result)["code"]!.GetValue<string>().Should().Be("invalid_request");
    }

    [Fact]
    public async Task Given_A_Webhook_No_Crawl_Starts_Since_Nothing_Would_Deliver_It()
    {
        // Arrange
        var url = NewSite().Url("/");
        var key = await IssueKeyAsync(Job.KeyName);

        // Act
        var result = await PostAsync(new { url, webhook = new { url } }, key, 422);

        // Assert
        Body(result)["code"]!.GetValue<string>().Should().Be("unprocessable");
    }

    private Task<IScenarioResult> PostAsync(object body, IssuedApiKey key, int status, string? idempotencyKey = null) =>
        Host.Scenario(scenario =>
        {
            scenario.Post.Json(body).ToUrl(PostCrawlEndpoint.Route);
            scenario.WithBearer(key.Secret);
            if (idempotencyKey is not null)
                scenario.WithRequestHeader(PostBatchEndpoint.KeyHeader, idempotencyKey);

            scenario.StatusCodeShouldBe(status);
        });

    private async Task<IScenarioResult> PostTextAsync(string body, int status)
    {
        var key = await IssueKeyAsync(Job.KeyName);

        return await Host.Scenario(scenario =>
        {
            scenario.Post.Text(body).ToUrl(PostCrawlEndpoint.Route);
            scenario.WithRequestHeader("Content-Type", "application/json");
            scenario.WithBearer(key.Secret);
            scenario.StatusCodeShouldBe(status);
        });
    }
}
