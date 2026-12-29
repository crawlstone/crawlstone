using System.Text.Json.Nodes;
using Crawlstone.Engine.Jobs.Projections;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Engine.Map.Requests;
using Crawlstone.Engine.Scrape.Formats;
using Crawlstone.Engine.Tests.Firecrawl.Support;
using Crawlstone.Engine.Tests.Infrastructure.Errors.Support;
using Crawlstone.Engine.Tests.Jobs.Support;

namespace Crawlstone.Engine.Tests.Firecrawl.Jobs;

public class CompatJobStartTests(JobsFixture fixture) : CompatJobsTestBase(fixture)
{
    [Fact]
    public async Task Given_A_Crawl_The_Answer_Is_Its_Id_And_Where_To_Ask()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var body = new { url = NewSite().Url("/"), sitemap = "skip", origin = "js-sdk@1" };

        // Act
        var result = await StartAsync(Crawls, body, key);
        var job = await Reader.GetAsync(IdOf(result), CallerOf(key), Ct);

        // Assert
        MembersOf(result).Should().BeEquivalentTo("success", "id", "url");
        Body(result)["success"]!.GetValue<bool>().Should().BeTrue();
        Body(result)["url"]!.GetValue<string>().Should().Be($"http://localhost/v2/crawl/{job.Id}");
        job.Kind.Should().Be(JobKind.Crawl);
    }

    [Fact]
    public async Task Given_Every_Option_Of_A_Crawl_Each_Reaches_The_Job()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var site = NewSite();
        var body = new
        {
            url = site.Url("/docs/"),
            limit = 7,
            maxDiscoveryDepth = 2,
            includePaths = new[] { "^/docs" },
            excludePaths = new[] { "^/docs/old" },
            regexOnFullURL = true,
            sitemap = "skip",
            ignoreQueryParameters = true,
            crawlEntireDomain = true,
            allowSubdomains = true,
            allowExternalLinks = true,
            delay = 0.5,
            maxConcurrency = 3,
            scrapeOptions = new { formats = new[] { "html" }, onlyMainContent = false }
        };

        // Act
        var id = await StartedAsync(Crawls, body, key);
        var request = await RequestOfAsync<CrawlRequest>(id);

        // Assert
        request.Limit.Should().Be(7);
        request.MaxDepth.Should().Be(2);
        request.IncludePaths.Should().Equal("^/docs");
        request.ExcludePaths.Should().Equal("^/docs/old");
        request.MatchFullUrl.Should().BeTrue();
        request.Sitemap.Should().Be(SitemapMode.Skip);
        request.IgnoreQueryParameters.Should().BeTrue();
        request.EntireDomain.Should().BeTrue();
        request.Subdomains.Should().BeTrue();
        request.ExternalLinks.Should().BeTrue();
        request.DelayMs.Should().Be(500);
        request.Concurrency.Should().Be(3);
        request.Scrape.Formats.Should().Equal(new HtmlFormat());
        request.Scrape.Content.MainOnly.Should().BeFalse();
    }

    [Fact]
    public async Task Given_No_Options_A_Crawl_Has_The_Defaults_Of_Firecrawl()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);

        // Act
        var id = await StartedAsync(Crawls, new { url = NewSite().Url("/") }, key);
        var request = await RequestOfAsync<CrawlRequest>(id);

        // Assert
        request.Limit.Should().Be(10_000);
        request.MaxDepth.Should().BeNull();
        request.Sitemap.Should().Be(SitemapMode.Include);
        request.IgnoreQueryParameters.Should().BeFalse();
        request.DelayMs.Should().BeNull();
        request.Webhook.Should().BeNull();
    }

    [Fact]
    public async Task Given_A_Batch_Its_Scrape_Options_Stand_At_The_Top()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var body = new { urls = NewSite().Urls(2), formats = new[] { "links" }, maxConcurrency = 2 };

        // Act
        var result = await StartAsync(Batches, body, key);
        var request = await RequestOfAsync<BatchRequest>(IdOf(result));

        // Assert
        MembersOf(result).Should().BeEquivalentTo("success", "id", "url");
        Body(result)["url"]!.GetValue<string>().Should().Be($"http://localhost/v2/batch/scrape/{IdOf(result)}");
        request.Concurrency.Should().Be(2);
        request.Scrape.Formats.Should().Equal(new LinksFormat { IncludeText = false });
    }

    [Fact]
    public async Task Given_Invalid_Urls_To_Ignore_They_Are_Told_And_The_Rest_Runs()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var body = new { urls = new[] { NewSite().Url("/1"), "ftp://nope" }, ignoreInvalidURLs = true };

        // Act
        var result = await StartAsync(Batches, body, key);
        var ended = await WaitForEndAsync(IdOf(result));

        // Assert
        Body(result)["invalidURLs"]!.AsArray().GetValues<string>().Should().Equal("ftp://nope");
        ended.Completed.Should().Be(1);
    }

    [Theory]
    [InlineData(Crawls, """{ }""", "url")]
    [InlineData(Crawls, """{ "url": " " }""", "url")]
    [InlineData(Crawls, """{ "url": "https://\u0378.test" }""", "url")]
    [InlineData(Crawls, """{ "url": "https://a.test", "limit": 0 }""", "limit")]
    [InlineData(Crawls, """{ "url": "https://a.test", "limit": "many" }""", "limit")]
    [InlineData(Crawls, """{ "url": "https://a.test", "maxDiscoveryDepth": -1 }""", "maxDiscoveryDepth")]
    [InlineData(Crawls, """{ "url": "https://a.test", "delay": -1 }""", "delay")]
    [InlineData(Crawls, """{ "url": "https://a.test", "delay": 1e300 }""", "delay")]
    [InlineData(Crawls, """{ "url": "https://a.test", "delay": 1e400 }""", "delay")]
    [InlineData(Crawls, """{ "url": "https://a.test", "delay": "NaN" }""", "delay")]
    [InlineData(Crawls, """{ "url": "https://a.test", "maxConcurrency": 0 }""", "maxConcurrency")]
    [InlineData(Crawls, """{ "url": "https://a.test", "sitemap": "maybe" }""", "sitemap")]
    [InlineData(Crawls, """{ "url": "https://a.test", "includePaths": ["("] }""", "includePaths[0]")]
    [InlineData(Crawls, """{ "url": "https://a.test", "scrapeOptions": 1 }""", "scrapeOptions")]
    [InlineData(
        Crawls, """{ "url": "https://a.test", "scrapeOptions": { "timeout": 1 } }""", "scrapeOptions.timeout")]
    [InlineData(
        Crawls, """{ "url": "https://a.test", "scrapeOptions": { "formats": ["menu"] } }""",
        "scrapeOptions.formats[0]")]
    [InlineData(
        Crawls, """{ "url": "https://a.test", "scrapeOptions": { "lockdown": true } }""", "scrapeOptions.lockdown")]
    [InlineData(Crawls, """{ "url": "https://a.test", "webhook": 1 }""", "webhook")]
    [InlineData(Crawls, """{ "url": "https://a.test", "webhook": "nonsense" }""", "webhook")]
    [InlineData(Crawls, """{ "url": "https://a.test", "webhook": "ftp://a.test" }""", "webhook")]
    [InlineData(Crawls, """{ "url": "https://a.test", "webhook": { } }""", "webhook.url")]
    [InlineData(
        Crawls, """{ "url": "https://a.test", "webhook": { "url": "https://a.test", "events": ["end"] } }""",
        "webhook.events[0]")]
    [InlineData(Batches, """{ }""", "urls")]
    [InlineData(Batches, """{ "urls": [] }""", "urls")]
    [InlineData(Batches, """{ "urls": ["https://a.test", "ftp://a.test"] }""", "urls[1]")]
    [InlineData(Batches, """{ "urls": ["https://a.test"], "timeout": 1 }""", "timeout")]
    [InlineData(Batches, """{ "urls": ["https://a.test"], "maxConcurrency": 0 }""", "maxConcurrency")]
    [InlineData(Batches, """{ "urls": ["https://a.test"], "appendToId": "1" }""", "appendToId")]
    public async Task Given_What_Crawlstone_Cannot_Take_The_Refusal_Names_The_Callers_Field(
        string route, string body, string field)
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);

        // Act
        var result = await StartAsync(route, JsonNode.Parse(body)!, key, 400);

        // Assert
        result.Assert.CompatRefusal(field);
    }

    // The SDKs drop the warning of a start, and Python's reads that of the status
    [Theory]
    [InlineData("""{ "ignoreRobotsTxt": true }""", "`ignoreRobotsTxt`")]
    [InlineData("""{ "deduplicateSimilarURLs": false }""", "`deduplicateSimilarURLs`")]
    [InlineData("""{ "scrapeOptions": { "redactPII": true } }""", "`redactPII`")]
    [InlineData("""{ "scrapeOptions": { "threatProtection": { "mode": "normal" } } }""", "`threatProtection`")]
    [InlineData("""{ "zeroDataRetention": true }""", "`zeroDataRetention`")]
    public async Task Given_An_Option_Crawlstone_Does_Not_Have_The_Answer_And_The_Status_Warn(
        string options, string named)
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var body = JsonNode.Parse(options)!.AsObject();
        body["url"] = NewSite().Url("/");

        // Act
        var result = await StartAsync(Crawls, body, key);
        var status = await GetAsync($"{Crawls}/{IdOf(result)}", key);

        // Assert
        Body(result)["warning"]!.GetValue<string>().Should().Contain(named);
        Body(status)["warning"]!.GetValue<string>().Should().Be(Body(result)["warning"]!.GetValue<string>());
    }

    // Ignored, it would crawl the whole site
    [Theory]
    [InlineData("/v2/crawl")]
    [InlineData("/v2/crawl/params-preview")]
    public async Task Given_A_Prompt_Without_A_Language_Model_Nothing_Starts(string route)
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);

        // Act
        var result = await StartAsync(route, new { url = NewSite().Url("/"), prompt = "only the blog" }, key, 400);

        // Assert
        result.Assert.CompatError("LLM_UNAVAILABLE");
        Body(result)["error"]!.GetValue<string>().Should().Contain("`prompt`");
    }

    [Fact]
    public async Task Given_An_Empty_Prompt_It_Is_None()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);

        // Act
        var result = await StartAsync(Crawls, new { url = NewSite().Url("/"), prompt = "", sitemap = "skip" }, key);

        // Assert
        MembersOf(result).Should().BeEquivalentTo("success", "id", "url");
    }

    [Fact]
    public async Task Given_Zero_Data_Retention_The_Pages_Of_A_Crawl_Stay_Out_Of_The_Cache()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var body = new { url = NewSite().Url("/"), zeroDataRetention = true };

        // Act
        var id = await StartedAsync(Crawls, body, key);
        var request = await RequestOfAsync<CrawlRequest>(id);

        // Assert
        request.Scrape.Cache.Store.Should().BeFalse();
    }

    [Theory]
    [InlineData(null, 9, true)]
    [InlineData(null, 11, false)]
    [InlineData("order", 3_600, true)]
    [InlineData("order", 90_000, false)]
    public async Task Given_The_Same_Start_Again_It_Is_The_Same_Job_For_A_While(
        string? idempotencyKey, int seconds, bool isSame)
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var body = new { urls = NewSite().Urls(1) };

        // Act
        var first = await StartAsync(Batches, body, key, idempotencyKey: idempotencyKey);
        Fixture.Clock.Advance(TimeSpan.FromSeconds(seconds));
        var second = await StartAsync(Batches, body, key, idempotencyKey: idempotencyKey);

        // Assert
        (IdOf(first) == IdOf(second)).Should().Be(isSame);
    }

    [Fact]
    public async Task Given_The_Same_Start_Of_Another_Release_Of_The_Client_It_Is_The_Same_Job()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var urls = NewSite().Urls(1);

        // Act
        var first = await StartedAsync(Batches, new { urls, origin = "js-sdk@1" }, key);
        var second = await StartedAsync(Batches, new { urls, origin = "js-sdk@2" }, key);

        // Assert
        second.Should().Be(first);
    }

    [Fact]
    public async Task Given_The_Same_Start_Of_Another_Key_It_Is_Another_Job()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var other = await IssueKeyAsync(Job.OtherKeyName);
        var body = new { urls = NewSite().Urls(1) };

        // Act
        var first = await StartedAsync(Batches, body, key);
        var second = await StartedAsync(Batches, body, other);

        // Assert
        second.Should().NotBe(first);
    }

    [Fact]
    public async Task Given_The_Same_Idempotency_Key_With_Another_Body_It_Is_Refused_As_A_400()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var site = NewSite();
        await StartAsync(Batches, new { urls = site.Urls(1) }, key, idempotencyKey: Job.IdempotencyKey);

        // Act
        var result = await StartAsync(
            Batches, new { urls = site.Urls(2) }, key, status: 400, idempotencyKey: Job.IdempotencyKey);

        // Assert
        result.Assert.CompatError("IDEMPOTENCY_CONFLICT");
    }

    [Fact]
    public async Task Given_A_Job_Cancelled_A_Moment_Ago_The_Same_Start_Runs_Anew()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var held = new HeldPages(expected: 1);
        var site = NewSite();
        site.Answer = held.AnswerAsync;
        var body = new { urls = site.Urls(1) };
        var cancelled = await StartedAsync(Batches, body, key);
        await DeleteAsync($"{Batches}/{cancelled}", key);
        held.Open();

        // Act
        var second = await StartedAsync(Batches, body, key);
        var repeated = await StartedAsync(Batches, body, key);
        var ended = await WaitForEndAsync(second);

        // Assert
        second.Should().NotBe(cancelled);
        repeated.Should().Be(second);
        ended.Status.Should().Be(JobStatus.Completed);
    }

    private async Task<TRequest> RequestOfAsync<TRequest>(Guid id)
    {
        await using var session = NewSession();
        var job = await session.LoadAsync<Job>(id, Ct);

        return Service<JobRequests>().Open<TRequest>(job!);
    }
}
