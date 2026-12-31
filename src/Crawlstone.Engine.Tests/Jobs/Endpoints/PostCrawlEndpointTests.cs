using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Jobs.Endpoints;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Tests.Activity.Support;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Crawlstone.Engine.Tests.Jobs.Support;
using Microsoft.AspNetCore.Http.Features;

namespace Crawlstone.Engine.Tests.Jobs.Endpoints;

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
    public async Task Given_A_Body_It_May_Hold_A_Megabyte()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var limit = new BodySizeLimit();

        // Act
        await Host.Scenario(scenario =>
        {
            scenario.ConfigureHttpContext(http => http.Features.Set<IHttpMaxRequestBodySizeFeature>(limit));
            scenario.Post.Json(new { url = NewSite().Url("/") }).ToUrl(PostCrawlEndpoint.Route);
            scenario.WithBearer(key.Secret);
            scenario.StatusCodeShouldBe(202);
        });

        // Assert
        limit.MaxRequestBodySize.Should().Be(1_000_000);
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
        record.HasStartedJob.Should().BeTrue();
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
    [InlineData("""{ "url": "/a", "limit": 0, "maxDepth": -1 }""", "limit")]
    [InlineData("""{ "url": "/a", "includePaths": ["/a", "(", "["], "excludePaths": [""] }""", "includePaths[1]")]
    [InlineData(
        """{ "url": "/a", "webhook": { "url": "https://hooks.example/", "headers": { "a.b": null }, "events": [] } }""",
        "webhook.headers")]
    [InlineData("""{ "url": "/a", "concurrency": 0, "scrape": { "formats": [] } }""", "concurrency")]
    public async Task Given_Several_Broken_Fields_Only_The_First_Is_Named(string body, string field)
    {
        // Act
        var result = await PostTextAsync(body, 400);

        // Assert
        var errors = Body(result)["errors"]!.AsObject();
        errors.Select(error => error.Key).Should().Equal(field);
    }

    [Fact]
    public async Task Given_Several_Broken_Scrape_Fields_All_Are_Named_Without_The_Url()
    {
        // Arrange
        const string body = """{ "url": "/a", "scrape": { "formats": [], "request": { "timeoutMs": 1 } } }""";

        // Act
        var result = await PostTextAsync(body, 400);

        // Assert
        var errors = Body(result)["errors"]!.AsObject();
        errors.Select(error => error.Key).Should().Equal("scrape.formats", "scrape.request.timeoutMs");
    }

    [Theory]
    [InlineData("""{ "url": "ftp://shop.example/" }""")]
    [InlineData("""{ "url": "file:///etc/hosts" }""")]
    public async Task Given_A_Start_Address_That_Is_No_Web_Address_It_Is_Blocked(string body)
    {
        // Act
        var result = await PostTextAsync(body, 400);

        // Assert
        Body(result)["code"]!.GetValue<string>().Should().Be("blocked_address");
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
    public async Task Given_A_Webhook_At_A_Private_Address_No_Crawl_Starts()
    {
        // Arrange
        var url = NewSite().Url("/");
        var key = await IssueKeyAsync(Job.KeyName);

        // Act
        var result = await PostAsync(new { url, webhook = new { url = "http://169.254.169.254/latest" } }, key, 400);
        var jobs = await Reader.ListAsync(new JobFilter(), CallerOf(key), Ct);

        // Assert
        Body(result)["code"]!.GetValue<string>().Should().Be("blocked_address");
        jobs.Items.Should().BeEmpty();
    }

    [Theory]
    [InlineData("url", """{ "url": "ftp://hooks.example/" }""")]
    [InlineData("url", """{ "url": "/hook" }""")]
    [InlineData("url", """{ "url": "https://anna:geheim@hooks.example/" }""")]
    [InlineData("events", """{ "url": "https://hooks.example/", "events": [] }""")]
    [InlineData("headers", """{ "url": "https://hooks.example/", "headers": { "Host": "a.example" } }""")]
    [InlineData("headers", """{ "url": "https://hooks.example/", "headers": { "X": "a\r\nY: b" } }""")]
    [InlineData("headers", """{ "url": "https://hooks.example/", "headers": { "content-type": "a/b" } }""")]
    [InlineData(
        "headers", """{ "url": "https://hooks.example/", "headers": { "x-crawlstone-signature": "sha256=0" } }""")]
    [InlineData("metadata", """{ "url": "https://hooks.example/", "metadata": { "order": null } }""")]
    public async Task Given_A_Webhook_That_Breaks_A_Rule_The_Refusal_Names_The_Field(string field, string webhook)
    {
        // Arrange
        var body = $$"""{ "url": "shop.example", "webhook": {{webhook}} }""";

        // Act
        var result = await PostTextAsync(body, 400);

        // Assert
        Body(result)["errors"]![$"webhook.{field}"].Should().NotBeNull();
        result.ReadAsText().Should().NotContain("geheim");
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
