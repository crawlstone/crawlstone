using System.Text.Json;
using Crawlstone.Engine.Tests.Contract.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Firecrawl.Exceptions;
using Firecrawl.Models;
using Microsoft.AspNetCore.Http;

namespace Crawlstone.Engine.Tests.Contract;

// Crawls and batches from their start to their end, as an app on the SDK runs them
public class JobContractTests(ContractFixture fixture) : ContractTestBase(fixture)
{
    private const int EverySecond = 1;

    [Fact]
    public async Task Given_A_Crawl_Longer_Than_One_Answer_The_Sdk_Gets_Every_Page_Once()
    {
        // Arrange
        var site = SiteWith(pages: 249);
        var client = await ClientAsync();

        // Act
        var job = await client.CrawlAsync(site.Url("/").AbsoluteUri, null, EverySecond, 120, Ct);

        // Assert
        job.Status.Should().Be("completed");
        job.Total.Should().Be(250);
        job.Completed.Should().Be(250);
        job.CreditsUsed.Should().Be(250);
        job.Next.Should().BeNull();
        job.Data.Should().HaveCount(250);
        job.Data!.Select(SourceOf).Should().OnlyHaveUniqueItems();
        job.Data![0].Markdown.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task Given_Every_Option_Of_A_Crawl_The_Sdk_Sends_It_Is_Taken()
    {
        // Arrange
        var site = SiteWith(pages: 3);
        var client = await ClientAsync();
        var options = new CrawlOptions
        {
            Prompt = "only the pages",
            IncludePaths = ["^/[12]?$"],
            ExcludePaths = ["^/2$"],
            MaxDiscoveryDepth = 3,
            Sitemap = "skip",
            IgnoreQueryParameters = true,
            DeduplicateSimilarURLs = true,
            Limit = 10,
            CrawlEntireDomain = true,
            AllowExternalLinks = false,
            AllowSubdomains = false,
            Delay = 0,
            MaxConcurrency = 2,
            RegexOnFullURL = false,
            ZeroDataRetention = false,
            Integration = "crawlstone-tests",
            ScrapeOptions = new ScrapeOptions
            {
                Formats = ["markdown", "links"]
            }
        };

        // Act
        var job = await client.CrawlAsync(site.Url("/").AbsoluteUri, options, EverySecond, 60, Ct);

        // Assert
        job.Status.Should().Be("completed");
        job.Data!.Select(SourceOf).Should().Equal(site.Url("/").AbsoluteUri, site.Url("/1").AbsoluteUri);
        job.Data![0].Links.Should().NotBeEmpty();
    }

    [Fact]
    public async Task Given_A_Batch_The_Sdk_Gets_Its_Pages_And_Those_That_Were_No_Address()
    {
        // Arrange
        var site = SiteWith(pages: 3);
        var client = await ClientAsync();
        string[] urls = [site.Url("/1").AbsoluteUri, "ftp://nope", site.Url("/missing").AbsoluteUri];
        var options = new BatchScrapeOptions
        {
            IgnoreInvalidURLs = true,
            MaxConcurrency = 1,
            Options = new ScrapeOptions
            {
                Formats = ["markdown"]
            }
        };

        // Act
        var started = await client.StartBatchScrapeAsync([.. urls], options, Ct);
        var job = await client.BatchScrapeAsync([.. urls], options, EverySecond, 60, Ct);

        // Assert
        started.Success.Should().BeTrue();
        started.InvalidURLs.Should().Equal("ftp://nope");
        job.Status.Should().Be("completed");
        job.Total.Should().Be(2);
        job.Completed.Should().Be(2);
        $"{job.Data![0].Metadata!["statusCode"]}".Should().Be("200");
        $"{job.Data[1].Metadata!["statusCode"]}".Should().Be("404");
    }

    [Fact]
    public async Task Given_A_Batch_For_A_Model_The_Sdk_Reads_What_It_Wrote_About_Each_Page()
    {
        // Arrange
        var client = await ClientAsync();
        var options = new BatchScrapeOptions
        {
            Options = new ScrapeOptions { Formats = ["summary", new JsonFormat { Prompt = "Prices" }] }
        };

        // Act
        var job = await client.BatchScrapeAsync([Site().Url("/").AbsoluteUri], options, EverySecond, 60, Ct);

        // Assert
        job.Status.Should().Be("completed");
        job.Data.Should().ContainSingle();
        job.Data![0].Summary.Should().Be(ContractFixture.Summary);
        JsonSerializer.Serialize(job.Data[0].Json).Should().Be("""{"price":12}""");
    }

    [Fact]
    public async Task Given_A_Long_Batch_With_Failed_Pages_The_Sdk_Gets_All_Others_Once()
    {
        // Arrange
        var site = SiteWith(pages: 120);
        var client = await ClientAsync();
        List<string> urls = [.. Enumerable.Range(1, 120).Select(number => site.Url($"/{number}").AbsoluteUri)];
        urls.InsertRange(50, [site.SecureUrl("/a").AbsoluteUri, site.SecureUrl("/b").AbsoluteUri]);

        // Act
        var job = await client.BatchScrapeAsync(urls, null, EverySecond, 120, Ct);

        // Assert
        job.Total.Should().Be(120);
        job.Completed.Should().Be(120);
        job.Data.Should().HaveCount(120);
        job.Data!.Select(SourceOf).Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public async Task Given_A_Batch_That_Runs_The_Sdk_Adds_To_It_And_Cancels_It()
    {
        // Arrange
        var gate = new TaskCompletionSource();
        var held = SiteAnswers.Held(gate.Task, SiteAnswers.Html(Scraping.Page));
        var site = Fixture.Site.NewHost().Answer("/1", held).Answer("/2", held);
        var client = await ClientAsync();
        var webhook = new WebhookConfig
        {
            Url = "https://receiver.invalid/hook",
            Events = ["completed"]
        };
        var options = new BatchScrapeOptions
        {
            Webhook = webhook
        };
        var started = await client.StartBatchScrapeAsync([site.Url("/1").AbsoluteUri], options, Ct);
        var adding = new BatchScrapeOptions
        {
            AppendToId = started.Id
        };

        // Act
        var added = await client.StartBatchScrapeAsync([site.Url("/2").AbsoluteUri], adding, Ct);
        var running = await client.GetBatchScrapeStatusAsync(started.Id!, Ct);
        var answer = await client.CancelBatchScrapeAsync(started.Id!, Ct);
        var cancelled = await client.GetBatchScrapeStatusAsync(started.Id!, Ct);
        gate.SetResult();

        // Assert
        added.Id.Should().Be(started.Id);
        running.Total.Should().Be(2);
        $"{answer["status"]}".Should().Be("cancelled");
        cancelled.Status.Should().Be("cancelled");
    }

    [Fact]
    public async Task Given_The_Same_Idempotency_Key_The_Sdk_Gets_The_Same_Batch()
    {
        // Arrange
        var site = SiteWith(pages: 1);
        var client = await ClientAsync();
        var options = new BatchScrapeOptions
        {
            IdempotencyKey = Scraping.Text
        };

        // Act
        var first = await client.StartBatchScrapeAsync([site.Url("/1").AbsoluteUri], options, Ct);
        Fixture.Clock.Advance(TimeSpan.FromHours(1));
        var second = await client.StartBatchScrapeAsync([site.Url("/1").AbsoluteUri], options, Ct);

        // Assert
        second.Id.Should().Be(first.Id);
    }

    [Fact]
    public async Task Given_A_Crawl_That_Runs_The_Sdk_Cancels_It()
    {
        // Arrange
        var gate = new TaskCompletionSource();
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Held(gate.Task, SiteAnswers.Html(Scraping.Page)));
        var client = await ClientAsync();
        var started = await client.StartCrawlAsync(site.Url("/").AbsoluteUri, null, Ct);

        // Act
        var running = await client.GetCrawlStatusAsync(started.Id!, Ct);
        var answer = await client.CancelCrawlAsync(started.Id!, Ct);
        var cancelled = await client.GetCrawlStatusAsync(started.Id!, Ct);
        gate.SetResult();

        // Assert
        running.Status.Should().Be("scraping");
        $"{answer["status"]}".Should().Be("cancelled");
        cancelled.Status.Should().Be("cancelled");
        cancelled.Next.Should().BeNull();
    }

    // This SDK repeats a 409, for three to four seconds by default. The others read it as "nothing to cancel"
    [Fact]
    public async Task Given_A_Crawl_That_Has_Ended_The_Sdk_Cannot_Cancel_It()
    {
        // Arrange
        var client = await ClientAsync();
        var job = await client.CrawlAsync(SiteWith(pages: 0).Url("/").AbsoluteUri, null, EverySecond, 60, Ct);
        var attempts = Calls.Attempts;

        // Act
        var failure = await Record.ExceptionAsync(() => client.CancelCrawlAsync(job.Id!, Ct));

        // Assert
        failure.Assert.Failed<FirecrawlException>(409, "CONFLICT");
        Calls.Attempts.Should().Be(attempts + 2);
    }

    [Fact]
    public async Task Given_Pages_Robots_Txt_Closes_The_Sdk_Reads_Them_Apart_From_The_Errors()
    {
        // Arrange
        var site = SiteWith(pages: 2).Robots("User-agent: *\nDisallow: /2");
        var client = await ClientAsync();
        var job = await client.CrawlAsync(site.Url("/").AbsoluteUri, null, EverySecond, 60, Ct);

        // Act
        var errors = await client.GetCrawlErrorsAsync(job.Id!, Ct);
        var blocked = (JsonElement)errors["robotsBlocked"];

        // Assert
        job.Total.Should().Be(2);
        job.Data.Should().HaveCount(2);
        blocked.EnumerateArray().Select(url => url.GetString()).Should().Equal(site.Url("/2").AbsoluteUri);
        $"{errors["errors"]}".Should().Be("[]");
    }

    [Fact]
    public async Task Given_A_Crawl_Whose_Start_Fails_The_Sdk_Returns_It_As_Failed()
    {
        // Arrange
        var site = SiteWith(pages: 0);
        var client = await ClientAsync();

        // Act
        var job = await client.CrawlAsync(site.SecureUrl("/").AbsoluteUri, null, EverySecond, 60, Ct);

        // Assert
        job.Status.Should().Be("failed");
        job.Data.Should().BeNullOrEmpty();
    }

    [Fact]
    public async Task Given_The_Job_Of_Another_Key_The_Sdk_Does_Not_Find_It()
    {
        // Arrange
        var owner = await ClientAsync();
        var stranger = await ClientAsync(keyName: $"{Scraping.Text} 2");
        var job = await owner.StartCrawlAsync(SiteWith(pages: 0).Url("/").AbsoluteUri, null, Ct);

        // Act
        var failure = await Record.ExceptionAsync(() => stranger.GetCrawlStatusAsync(job.Id!, Ct));

        // Assert
        failure.Assert.Failed<FirecrawlException>(404, "NOT_FOUND");
    }

    // A start page that links to all others
    private SiteHost SiteWith(int pages)
    {
        var paths = Enumerable.Range(1, pages).Select(number => $"/{number}").ToList();
        var links = string.Concat(paths.Select(path => $"<li><a href=\"{path}\">{path}</a></li>"));
        var site = Fixture.Site.NewHost().Answer("/", PageWith($"<ul>{links}</ul>"));
        foreach (var path in paths) site.Answer(path, PageWith(path));

        return site;
    }

    private static RequestDelegate PageWith(string content) =>
        SiteAnswers.Html($"<html><body><main><h1>Zirbe</h1><div>{content}</div></main></body></html>");

    private static string SourceOf(Document document) => $"{document.Metadata!["sourceURL"]}";
}
