using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Jobs.Endpoints;
using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Engine.Tests.Activity.Support;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Crawlstone.Engine.Tests.Jobs.Support;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Jobs.Endpoints;

public class PostBatchEndpointTests(JobsFixture fixture) : JobsTestBase(fixture)
{
    [Fact]
    public async Task Starts_A_Job_And_Says_Where_It_Is()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var site = NewSite();

        // Act
        var result = await PostAsync(new { urls = site.Urls(3) }, key, 202);
        var id = Body(result)["id"]!.GetValue<Guid>();
        var job = await WaitForEndAsync(id);

        // Assert
        Body(result)["kind"]!.GetValue<string>().Should().Be("batch");
        Body(result)["status"]!.GetValue<string>().Should().Be("running");
        Body(result)["invalidUrls"]!.AsArray().Should().BeEmpty();
        result.Context.Response.Headers.Location.ToString().Should().Be($"/api/v1/jobs/{id}");
        job.Completed.Should().Be(3);
    }

    [Fact]
    public async Task Given_Real_Pages_They_Are_Scraped_With_The_Options_Sent()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html($"<main><p>{Job.Text}</p></main>"));
        var headers = new Dictionary<string, string>
        {
            ["X-Tenant"] = Job.Secret
        };

        // Act
        var result = await PostAsync(new { urls = new[] { site.Url("/") }, scrape = new { request = new { headers } } }, key, 202);
        var id = Body(result)["id"]!.GetValue<Guid>();
        await WaitForEndAsync(id);
        var pages = await Reader.ListPagesAsync(id, new JobPageFilter(Include: JobPageExtra.Content), Member, Ct);

        // Assert
        pages.Items.Should().ContainSingle();
        pages.Items[0].Content!.Markdown.Should().Contain(Job.Text);
        site.Requests
            .Single(request => request.Path == "/")
            .Headers.Should().Contain(KeyValuePair.Create("X-Tenant", Job.Secret));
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
        var result = await PostAsync(new { urls = site.Urls(2), scrape = new { request = new { headers } } }, key, 202);
        var record = await Host.WaitForRecordAsync(result.RequestId, Ct);

        // Assert
        record.Kind.Should().Be(RequestKind.Batch);
        record.Outcome.Should().Be(RequestOutcome.Succeeded);
        record.Host.Should().Be(site.Host);
        record.Options.Should().Contain("Cookie");
        record.Options.Should().NotContain(Job.Secret);
    }

    [Theory]
    [InlineData("""{ "urls": [] }""", "urls")]
    [InlineData("""{ "urls": ["https://shop.example/", "/a"] }""", "urls[1]")]
    [InlineData("""{ "urls": ["https://shop.example/", null] }""", "urls[1]")]
    [InlineData("""{ "urls": ["https://shop.example/"], "concurrency": 0 }""", "concurrency")]
    [InlineData("""{ "urls": ["https://shop.example/"], "scrape": { "formats": [] } }""", "scrape.formats")]
    [InlineData("""{ "urls": ["https://shop.example/"], "scrape": { "request": { "timeoutMs": 1 } } }""", "scrape.request.timeoutMs")]
    public async Task Given_A_Broken_Rule_The_Answer_Names_The_Field(string body, string field)
    {
        // Act
        var result = await PostTextAsync(body, 400);

        // Assert
        Body(result)["code"]!.GetValue<string>().Should().Be("invalid_request");
        Body(result)["errors"]!.AsObject().Should().ContainKey(field);
    }

    [Theory]
    [InlineData("""{ "urls": [], "concurrency": 0 }""", "urls")]
    [InlineData("""{ "urls": ["/a"], "concurrency": 0, "scrape": { "formats": [] } }""", "concurrency")]
    public async Task Given_Several_Broken_Fields_Only_The_First_Is_Named(string body, string field)
    {
        // Act
        var result = await PostTextAsync(body, 400);

        // Assert
        var errors = Body(result)["errors"]!.AsObject();
        errors.Select(error => error.Key).Should().Equal(field);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("{ ")]
    [InlineData("{}")]
    [InlineData("""{ "urls": ["https://shop.example/"], "unknown": 1 }""")]
    public async Task Given_A_Body_That_Is_No_Batch_It_Is_Refused(string body)
    {
        // Act
        var result = await PostTextAsync(body, 400);

        // Assert
        Body(result)["code"]!.GetValue<string>().Should().Be("invalid_request");
    }

    [Fact]
    public async Task Given_A_Webhook_At_A_Private_Address_No_Batch_Starts()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var webhook = new
        {
            url = "http://169.254.169.254/latest"
        };

        // Act
        var result = await PostAsync(new { urls = NewSite().Urls(1), webhook }, key, 400);
        var jobs = await Reader.ListAsync(new JobFilter(), CallerOf(key), Ct);

        // Assert
        Body(result)["code"]!.GetValue<string>().Should().Be("blocked_address");
        jobs.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_Only_Formats_That_Need_A_Model_And_None_Is_There_No_Job_Starts()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var scrape = new
        {
            formats = new[] { "summary" }
        };

        // Act
        var result = await PostAsync(new { urls = NewSite().Urls(1), scrape }, key, 503);

        // Assert
        Body(result)["code"]!.GetValue<string>().Should().Be("llm_unavailable");
    }

    [Fact]
    public async Task Given_Invalid_Urls_To_Ignore_The_Others_Run_And_The_Answer_Lists_Them()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var site = NewSite();
        string[] urls = [site.Url("/a"), "/no/address", "ftp://shop.example/"];

        // Act
        var result = await PostAsync(new { urls, ignoreInvalidUrls = true }, key, 202);
        var job = await WaitForEndAsync(Body(result)["id"]!.GetValue<Guid>());

        // Assert
        job.Total.Should().Be(1);
        Body(result)["invalidUrls"]!
            .AsArray()
            .Select(url => url!.GetValue<string>())
            .Should().Equal("/no/address", "ftp://shop.example/");
    }

    [Fact]
    public async Task Given_Only_Invalid_Urls_To_Ignore_The_Job_Has_Failed()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);

        // Act
        var result = await PostAsync(new { urls = new[] { "/a" }, ignoreInvalidUrls = true }, key, 202);
        var job = await Reader.GetAsync(Body(result)["id"]!.GetValue<Guid>(), Member, Ct);

        // Assert
        Body(result)["status"]!.GetValue<string>().Should().Be("failed");
        job.Total.Should().Be(0);
        job.Status.Should().Be(JobStatus.Failed);
        job.Error.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task Given_10000_Urls_The_Batch_Starts_And_One_More_Is_Refused()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var held = new HeldPages(1);
        var site = NewSite();
        site.Answer = held.AnswerAsync;

        // Act
        var started = await PostAsync(new { urls = site.Urls(10_000) }, key, 202);
        await PostAsync(new { urls = site.Urls(10_001) }, key, 400);

        var id = Body(started)["id"]!.GetValue<Guid>();
        var job = await Canceller.CancelAsync(id, Member, Ct);

        // Assert
        job.Total.Should().Be(10_000);
        job.Status.Should().Be(JobStatus.Cancelled);
    }

    [Fact]
    public async Task Given_The_Same_Idempotency_Key_The_Same_Job_Comes_Back()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var body = new { urls = NewSite().Urls(1) };

        // Act
        var results = await Task.WhenAll(
            PostAsync(body, key, 202, Job.IdempotencyKey),
            PostAsync(body, key, 202, Job.IdempotencyKey),
            PostAsync(body, key, 202, Job.IdempotencyKey));

        // Assert
        results
            .Select(result => Body(result)["id"]!.GetValue<Guid>())
            .Distinct()
            .Should().ContainSingle();
    }

    [Fact]
    public async Task Given_An_Idempotency_Key_Used_For_Another_Body_It_Is_A_Conflict()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var site = NewSite();
        await PostAsync(new { urls = site.Urls(1) }, key, 202, Job.IdempotencyKey);

        // Act
        var result = await PostAsync(new { urls = site.Urls(2) }, key, 409, Job.IdempotencyKey);

        // Assert
        Body(result)["code"]!.GetValue<string>().Should().Be("idempotency_conflict");
    }

    [Fact]
    public async Task Given_The_Idempotency_Key_Of_Another_Caller_Another_Job_Starts()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var other = await IssueKeyAsync(Job.OtherKeyName);
        var body = new { urls = NewSite().Urls(1) };

        // Act
        var first = await PostAsync(body, key, 202, Job.IdempotencyKey);
        var second = await PostAsync(body, other, 202, Job.IdempotencyKey);

        // Assert
        Body(second)["id"]!.GetValue<Guid>().Should().NotBe(Body(first)["id"]!.GetValue<Guid>());
    }

    [Fact]
    public async Task Given_No_Key_Nothing_Starts()
    {
        // Arrange
        var site = NewSite();

        // Act & Assert
        await Host.Scenario(scenario =>
        {
            scenario.Post.Json(new { urls = site.Urls(1) }).ToUrl(PostBatchEndpoint.Route);
            scenario.StatusCodeShouldBe(401);
        });
    }

    private Task<IScenarioResult> PostAsync(object body, IssuedApiKey key, int status, string? idempotencyKey = null) =>
        Host.Scenario(scenario =>
        {
            scenario.Post.Json(body).ToUrl(PostBatchEndpoint.Route);
            scenario.WithBearer(key.Secret);
            if (idempotencyKey is not null) scenario.WithRequestHeader(PostBatchEndpoint.KeyHeader, idempotencyKey);
            scenario.StatusCodeShouldBe(status);
        });

    private async Task<IScenarioResult> PostTextAsync(string body, int status)
    {
        var key = await IssueKeyAsync(Job.KeyName);

        return await Host.Scenario(scenario =>
        {
            scenario.Post.Text(body).ToUrl(PostBatchEndpoint.Route);
            scenario.WithBearer(key.Secret);
            scenario.WithRequestHeader("content-type", "application/json");
            scenario.StatusCodeShouldBe(status);
        });
    }
}
