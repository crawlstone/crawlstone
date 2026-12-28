using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Infrastructure.Blobs;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Scrape.Cache;
using Crawlstone.Engine.Scrape.Formats;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Scrape.Support;
using Crawlstone.Engine.Tests.Testing.Assertions;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Scrape.Cache;

public class PageCacheTests(ScrapingFixture fixture) : ScrapingTestBase(fixture)
{
    private const int MaxDocument = 20 * 1_024 * 1_024;

    [Fact]
    public async Task Given_A_Page_Fetched_Before_Other_Formats_Of_It_Need_No_Visit()
    {
        // Arrange
        var site = Site();
        var other = PageOf(site) with
        {
            Formats = [new RawHtmlFormat(), new LinksFormat()]
        };

        // Act
        var first = await ScrapeAsync(PageOf(site));
        var second = await ScrapeAsync(other);

        // Assert
        first.Fetch.Cache.Should().Be(CacheStatus.Miss);
        first.Fetch.CachedAt.Should().BeNull();
        second.Fetch.Cache.Should().Be(CacheStatus.Hit);
        second.Fetch.CachedAt.Should().Be(Fixture.Clock.GetUtcNow());
        second.Fetch.Attempts.Should().BeEmpty();
        second.RawHtml.Should().Be(Scraping.Page);
        second.Links.Should().ContainSingle();
        PageVisitsOf(site).Should().Be(1);
    }

    [Fact]
    public async Task Given_No_Age_The_Page_Is_Fetched_And_Replaces_The_Cached_One()
    {
        // Arrange
        var site = Changing();
        await ScrapeAsync(PageOf(site));
        var replaced = await EntryOfAsync(site);

        // Act
        var fresh = await ScrapeAsync(PageOf(site) with { Cache = new CacheOptions { MaxAgeMs = 0 } });
        var cached = await ScrapeAsync(PageOf(site));

        // Assert
        fresh.Markdown.Should().Contain(Scraping.Changed);
        fresh.Fetch.Cache.Should().Be(CacheStatus.Bypass);
        cached.Markdown.Should().Contain(Scraping.Changed);
        cached.Fetch.Cache.Should().Be(CacheStatus.Hit);
        (await HasBlobAsync(replaced!.BodyBlob)).Should().BeFalse();
    }

    [Fact]
    public async Task Given_An_Answer_To_A_Callers_Own_Header_Nobody_Else_Gets_It()
    {
        // Arrange
        var site = Changing();
        var request = PageOf(site) with
        {
            Request = new RequestOptions
            {
                Headers = new Dictionary<string, string> { ["Cookie"] = Scraping.Secret }
            }
        };

        // Act
        var own1 = await ScrapeAsync(request);
        var plain = await ScrapeAsync(PageOf(site));
        var own2 = await ScrapeAsync(request);

        // Assert
        own1.Fetch.Cache.Should().Be(CacheStatus.Bypass);
        plain.Fetch.Cache.Should().Be(CacheStatus.Miss);
        own2.Fetch.Cache.Should().Be(CacheStatus.Bypass);
        PageVisitsOf(site).Should().Be(3);
    }

    [Fact]
    public async Task Given_A_Cookie_From_The_Site_The_Cache_Does_Not_Keep_It()
    {
        // Arrange
        var answer = SiteAnswers.Html(Scraping.Page).With("Set-Cookie", Scraping.Secret).With("ETag", "\"1\"");
        var site = Fixture.Site.NewHost().Answer("/", answer);

        // Act
        await ScrapeAsync(PageOf(site));

        // Assert
        var entry = await EntryOfAsync(site);
        entry!.Headers.Keys.Should().Equal("ETag");
    }

    [Theory]
    [InlineData(404)]
    [InlineData(500)]
    [InlineData(403)]
    public async Task Given_An_Error_Page_It_Is_Not_Kept(int status)
    {
        // Arrange
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html(Scraping.Page, status));

        // Act
        await ScrapeAsync(PageOf(site));

        // Assert
        (await EntryOfAsync(site)).Should().BeNull();
    }

    [Fact]
    public async Task Given_A_Request_That_Stores_Nothing_The_Next_One_Visits_The_Site()
    {
        // Arrange
        var site = Site();

        // Act
        await ScrapeAsync(PageOf(site) with { Cache = new CacheOptions { Store = false } });
        var next = await ScrapeAsync(PageOf(site));

        // Assert
        next.Fetch.Cache.Should().Be(CacheStatus.Miss);
    }

    [Fact]
    public async Task Given_A_Least_Age_And_No_Such_Page_Nothing_Is_Fetched()
    {
        // Arrange
        var site = Site();
        var request = PageOf(site) with { Cache = new CacheOptions { MinAgeMs = 1_000 } };

        // Act
        await ((Func<Task>)(() => ScrapeAsync(request))).Assert.FailsWithAsync(ErrorCode.NotCached);

        // Assert
        site.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Page_In_A_Charset_Of_The_Header_The_Cached_One_Reads_The_Same()
    {
        // Arrange
        var body = System.Text.Encoding.Latin1.GetBytes($"<p>Käse für {Scraping.Text}</p>");
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Bytes(body, "text/html; charset=iso-8859-1"));

        // Act
        var fetched = await ScrapeAsync(PageOf(site));
        var cached = await ScrapeAsync(PageOf(site));

        // Assert
        cached.Fetch.Cache.Should().Be(CacheStatus.Hit);
        cached.Markdown.Should().Contain("Käse für");
        cached.Markdown.Should().Be(fetched.Markdown);
        cached.ContentType.Should().Be(fetched.ContentType);
    }

    [Theory]
    [InlineData(MaxDocument, true)]
    [InlineData(MaxDocument + 1, false)]
    public async Task Given_A_Large_Body_It_Is_Kept_Up_To_The_Limit_Of_The_Reader(int size, bool isKept)
    {
        // Arrange
        var body = new byte[size];
        body.AsSpan().Fill((byte)'a');
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Bytes(body, "text/plain"));

        // Act
        await Xunit.Record.ExceptionAsync(() => ScrapeAsync(PageOf(site)));

        // Assert
        (await EntryOfAsync(site) is not null).Should().Be(isKept);
    }

    [Fact]
    public async Task Given_A_Database_That_Hangs_As_It_Reads_The_Page_Counts_As_Missing()
    {
        // Arrange
        var site = Site();
        var blobs = new HangingBlobs();
        var time = new FakeTimeProvider();
        var cache = ActivatorUtilities.CreateInstance<PageCache>(Host.Services, blobs, new NetworkClock(time));
        await ScrapeAsync(PageOf(site));

        // Act
        var search = cache.FindAsync(QueryOf(PageOf(site)), Ct);
        await blobs.Asked.WaitAsync(Ct);
        time.Advance(PageCache.ReadLimit);
        var page = await search;

        // Assert
        page.Should().BeNull();
    }

    [Fact]
    public async Task Given_Warnings_Of_The_Fetch_The_Cached_Page_Tells_Them_Again()
    {
        // Arrange
        var request = PageOf(Site());
        var cache = Host.Services.GetRequiredService<PageCache>();
        var page = FetchedPages.Html(Scraping.Page) with { RequestedUrl = request.Url, FinalUrl = request.Url };
        var outcome = new FetchOutcome(page, FetchRung.Http, [new FetchAttempt(
            FetchRung.Http, AttemptOutcome.Ok, Reason: null, StatusCode: 200, Duration: TimeSpan.Zero)])
        {
            Warnings = [Scraping.Changed]
        };

        // Act
        await cache.StoreAsync(QueryOf(request), outcome);
        var cached = await cache.FindAsync(QueryOf(request), Ct);

        // Assert
        cached!.Outcome.Warnings.Should().Equal(Scraping.Changed);
    }

    [Fact]
    public async Task Given_A_Page_Fetched_For_Its_Picture_The_Cached_One_Tells_What_Is_Wrong_With_Its_Content()
    {
        // Arrange
        const string ofPicture = "The screenshot was cut.";
        var request = PageOf(Site()) with { Formats = [new MarkdownFormat(), new ScreenshotFormat()] };
        var cache = Host.Services.GetRequiredService<PageCache>();
        var page = FetchedPages.Html(Scraping.Page) with { RequestedUrl = request.Url, FinalUrl = request.Url };
        var outcome = new FetchOutcome(page, FetchRung.Browser, [new FetchAttempt(
            FetchRung.Browser, AttemptOutcome.Ok, Reason: null, StatusCode: 200, Duration: TimeSpan.Zero)])
        {
            Warnings = [ofPicture, Scraping.Changed],
            ContentWarnings = [Scraping.Changed]
        };

        // Act
        await cache.StoreAsync(QueryOf(request), outcome);
        var cached = await cache.FindAsync(QueryOf(request with { Formats = [new MarkdownFormat()] }), Ct);

        // Assert
        cached!.Outcome.Warnings.Should().Equal(Scraping.Changed);
    }

    [Fact]
    public async Task Given_A_Wall_That_Comes_As_A_Success_The_Result_Warns_And_It_Is_Not_Kept()
    {
        // Arrange
        const string wall = "<h4>Weiter</h4><form action=\"/errors/validateCaptcha\"><button>Weiter</button></form>";
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html(wall));

        // Act
        var result = await ScrapeAsync(PageOf(site));

        // Assert
        result.Fetch.Attempts.Should().OnlyContain(attempt => attempt.Outcome == AttemptOutcome.Blocked);
        result.Warnings.Should().Contain("The site refused automated access.");
        site.Paths.Should().NotContain("/errors/validateCaptcha");
        (await EntryOfAsync(site)).Should().BeNull();
    }

    [Fact]
    public async Task Given_A_Consent_Page_The_Result_And_The_Cached_One_Warn_And_Nothing_Is_Clicked()
    {
        // Arrange
        const string warning = "The site showed its consent page instead of the page asked for.";
        const string consent = "<p>Welcome</p><form action=\"/agree\"><button>Accept cookies</button></form>";
        var site = Fixture.Site.NewHost()
            .Answer("/", SiteAnswers.Redirect("/consent/"))
            .Answer("/consent/", SiteAnswers.Html(consent));

        // Act
        var first = await ScrapeAsync(PageOf(site));
        var second = await ScrapeAsync(PageOf(site));

        // Assert
        first.Warnings.Should().Equal(warning);
        second.Fetch.Cache.Should().Be(CacheStatus.Hit);
        second.Warnings.Should().Equal(warning);
        site.Paths.Should().NotContain("/agree");
    }

    private SiteHost Changing() =>
        Fixture.Site.NewHost().Answer("/", SiteAnswers.InTurn(
            SiteAnswers.Html(Scraping.Page),
            SiteAnswers.Html($"<p>{Scraping.Changed}</p>")));

    private static int PageVisitsOf(SiteHost site) => site.Paths.Count(path => path == "/");

    private async Task<CachedPage?> EntryOfAsync(SiteHost site)
    {
        await using var session = NewSession();
        return await session.LoadAsync<CachedPage>(QueryOf(PageOf(site)).CacheId, Ct);
    }

    private static PageQuery QueryOf(ScrapeRequest request) => PageQuery.Of(request, new PageCacheOptions())!;

    private async Task<bool> HasBlobAsync(string token)
    {
        await using var blob = await Host.Services
            .GetRequiredService<IBlobStore>()
            .OpenAsync(token, Ct);

        return blob is not null;
    }
}
