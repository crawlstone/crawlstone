using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Jobs.Events;
using Crawlstone.Engine.Jobs.Projections;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Scrape.Formats;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Tests.Jobs.Support;
using Microsoft.AspNetCore.DataProtection;

namespace Crawlstone.Engine.Tests.Jobs.Requests;

public class JobRequestsTests : UnitTestBase
{
    private readonly JobRequests _requests = new(new EphemeralDataProtectionProvider());

    private JobsTestData Job => Data.Of<JobsTestData>();

    [Fact]
    public void Given_Secrets_The_Event_Holds_None_In_Clear()
    {
        // Arrange
        var headers = new Dictionary<string, string>
        {
            ["Authorization"] = Job.Secret
        };

        var webhook = new JobWebhook
        {
            Url = new Uri($"https://hooks.example/{Job.Secret}"),
            Headers = headers
        };

        var request = Batch() with
        {
            Webhook = webhook,
            Scrape = new ScrapeOptions
            {
                Request = new RequestOptions { Headers = headers },
                Browser = new BrowserOptions { Actions = [new TypeAction { Text = Job.Secret }] }
            }
        };

        // Act
        var started = Seal(request);

        // Assert
        started.Request.GetRawText().Should().Contain("Authorization");
        started.Request.GetRawText().Should().NotContain(Job.Secret);
        started.ProtectedRequest.Should().NotContain(Job.Secret);
    }

    [Fact]
    public void Gives_Back_The_Request_With_Its_Secrets_And_Without_Its_Addresses()
    {
        // Arrange
        var headers = new Dictionary<string, string>
        {
            ["Authorization"] = Job.Secret
        };

        var scrape = new ScrapeOptions
        {
            Formats = [new MarkdownFormat(), new LinksFormat()],
            Request = new RequestOptions { Headers = headers, TimeoutMs = 5_000 }
        };

        var request = Batch() with
        {
            Concurrency = 3,
            Scrape = scrape
        };

        // Act
        var opened = _requests.Open<BatchRequest>(JobOf(Seal(request)));

        // Assert
        opened.Urls.Should().BeEmpty();
        opened.Concurrency.Should().Be(3);
        opened.Scrape.Formats.Should().Equal(scrape.Formats);
        opened.Scrape.Request.TimeoutMs.Should().Be(5_000);
        opened.Scrape.Request.Headers.Should().Equal(headers);
    }

    [Theory]
    [InlineData("a\0b", true)]
    [InlineData(@"a\u0000b", false)]
    public void Given_A_Null_Character_The_Request_Is_Refused_And_Its_Spelling_Is_Not(string prompt, bool isRefused)
    {
        // Arrange
        var request = Batch() with
        {
            Scrape = new ScrapeOptions { Formats = [new MarkdownFormat(), new JsonFormat { Prompt = prompt }] }
        };

        // Act
        var thrown = Record.Exception(() => Seal(request));

        // Assert
        (thrown is CrawlstoneException { Error.Code: ErrorCode.InvalidRequest }).Should().Be(isRefused);
    }

    [Theory]
    [InlineData("https://shop.example/a", true)]
    [InlineData("https://www.shop.example/a", true)]
    [InlineData("http://shop.example/a", false)]
    [InlineData("https://shop.example:8443/a", false)]
    [InlineData("https://login.shop.example/a", false)]
    [InlineData("https://other.example/a", false)]
    public void Given_A_Crawl_Only_The_Pages_Of_Its_Site_Get_What_The_Caller_Sends_And_Types(string page, bool isOfSite)
    {
        // Arrange
        var job = JobOf(_requests.Seal(CrawlWithSecrets(), keyId: null));

        // Act
        var request = _requests.RequestOf(job, new Uri(page));

        // Assert
        request.Browser.Mobile.Should().BeTrue();
        request.Browser.Actions.Should().HaveCount(isOfSite ? 1 : 0);
        request.Request.Headers.Should().HaveCount(isOfSite ? 1 : 0);
    }

    [Theory]
    [InlineData("https://login.shop.example/a", true)]
    [InlineData("http://login.shop.example/a", false)]
    [InlineData("https://shop.example.other.example/a", false)]
    public void Given_A_Crawl_Of_All_Subdomains_Their_Pages_Get_It_Too(string page, bool isOfSite)
    {
        // Arrange
        var crawl = CrawlWithSecrets() with
        {
            Subdomains = true
        };

        // Act
        var request = _requests.RequestOf(JobOf(_requests.Seal(crawl, keyId: null)), new Uri(page));

        // Assert
        request.Browser.Actions.Should().HaveCount(isOfSite ? 1 : 0);
        request.Request.Headers.Should().HaveCount(isOfSite ? 1 : 0);
    }

    private CrawlRequest CrawlWithSecrets()
    {
        var headers = new Dictionary<string, string>
        {
            ["Authorization"] = Job.Secret
        };

        var scrape = new ScrapeOptions
        {
            Request = new RequestOptions { Headers = headers },
            Browser = new BrowserOptions { Mobile = true, Actions = [new TypeAction { Text = Job.Secret }] }
        };

        return new CrawlRequest
        {
            Url = new Uri("https://shop.example/"),
            Scrape = scrape
        };
    }

    private static BatchRequest Batch() =>
        new()
        {
            Urls = ["https://shop.example/a"]
        };

    private JobStarted Seal(BatchRequest request) => _requests.Seal(request, BatchUrls.Of(request.Urls), keyId: null);

    private Job JobOf(JobStarted started) =>
        new()
        {
            Id = Guid.Empty,
            Kind = started.Kind,
            Request = started.Request,
            StartedAt = DateTimeOffset.UnixEpoch,
            ProtectedRequest = started.ProtectedRequest
        };
}
