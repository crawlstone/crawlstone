using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.ApiKeys;
using Crawlstone.Engine.ApiKeys.Limits;
using Crawlstone.Engine.Content.Options;
using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Infrastructure.Blobs;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Scrape;
using Crawlstone.Engine.Scrape.Cache;
using Crawlstone.Engine.Scrape.Formats;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Scrape.Runs;
using Crawlstone.Engine.Tests.Activity.Support;
using Crawlstone.Engine.Tests.Scrape.Support;
using Crawlstone.Engine.Tests.Testing.Assertions;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Tests.Scrape.Runs;

public class ScraperTests(ScrapingFixture fixture) : ScrapingTestBase(fixture)
{
    // The shortest a request may ask for
    private const int ShortMs = 1_000;

    [Fact]
    public async Task Given_No_Free_Slot_The_Timeout_Of_The_Request_Counts_The_Wait()
    {
        // Arrange
        var site = Site();
        var slots = await TakeEverySlotAsync();

        // Act
        await Scrape(WithTimeout(site)).Assert.FailsWithAsync(ErrorCode.Timeout);

        // Assert
        slots.ForEach(slot => slot.Dispose());
        site.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_No_Free_Slot_A_Page_Of_A_Job_Needs_None()
    {
        // Arrange
        var slots = await TakeEverySlotAsync();

        // Act
        var result = await Scraper.ScrapeAsync(PageOf(Site()), Job, Ct);
        var record = await Host.WaitForRecordAsync(result.Id, Ct);

        // Assert
        slots.ForEach(slot => slot.Dispose());
        result.Markdown.Should().Contain(Scraping.Text);
        record.Kind.Should().Be(RequestKind.JobPage);
    }

    [Fact]
    public async Task Given_A_Slow_Site_The_Failure_Names_The_Timeout_Of_The_Request()
    {
        // Arrange
        var visit = new HeldVisit();
        var site = Fixture.Site.NewHost().Answer("/", visit.AnswerAsync);

        // Act
        var error = await Scrape(WithTimeout(site)).Assert.FailsWithAsync(ErrorCode.Timeout);

        // Assert
        error.Message.Should().Contain("1 second");
        await visit.Left.WaitAsync(Timeouts.Tracked, TimeProvider.System, Ct);
    }

    [Fact]
    public async Task Given_A_Page_That_Takes_Long_To_Read_The_Timeout_Counts_It()
    {
        // Arrange
        var scraper = ActivatorUtilities.CreateInstance<Scraper>(Host.Services, new StalledReader());
        Func<Task> act = () => scraper.ScrapeAsync(WithTimeout(Site()), Member, Ct);

        // Act & Assert
        await act.Assert.FailsWithAsync(ErrorCode.Timeout);
    }

    [Fact]
    public async Task Given_Only_Formats_Of_A_Model_It_Fails_Without_A_Visit()
    {
        // Arrange
        var site = Site();
        var request = PageOf(site) with
        {
            Formats = [new SummaryFormat()]
        };

        // Act
        var error = await Scrape(request).Assert.FailsWithAsync(ErrorCode.LlmUnavailable);

        // Assert
        error.NotConfigured.Should().BeTrue();
        site.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Format_Of_A_Model_Among_Others_It_Is_Left_Out_With_A_Warning()
    {
        // Arrange
        var request = PageOf(Site()) with
        {
            Formats = [new MarkdownFormat(), new SummaryFormat()]
        };

        // Act
        var result = await ScrapeAsync(request);

        // Assert
        result.Summary.Should().BeNull();
        result.Markdown.Should().Contain(Scraping.Text);
        result.Warnings.Should().ContainSingle(warning => warning.Contains("`summary`"));
    }

    [Fact]
    public async Task Given_A_Page_That_Refuses_Robots_The_Result_Warns()
    {
        // Arrange
        var answer = SiteAnswers.Html("<title>Just a moment...</title>", 403).With("cf-mitigated", "challenge");
        var site = Fixture.Site.NewHost().Answer("/", answer);

        // Act
        var result = await ScrapeAsync(PageOf(site));

        // Assert
        result.StatusCode.Should().Be(403);
        result.Fetch.Attempts[^1].Outcome.Should().Be(AttemptOutcome.Blocked);
        result.Warnings.Should().Contain("The site refused automated access.");
    }

    [Fact]
    public async Task Given_A_Page_React_Streams_All_Of_It_Comes_Over_Http()
    {
        // Arrange
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html(Scraping.Streamed));

        // Act
        var result = await ScrapeAsync(PageOf(site));

        // Assert
        result.Fetch.Rung.Should().Be(FetchRung.Http);
        result.Markdown.Should().Contain(Scraping.Text);
        result.Markdown.Should().Contain(Scraping.Changed);
        result.Warnings.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Page_Whose_Text_Is_Lost_The_Result_Warns_And_The_Page_Is_Not_Cached()
    {
        // Arrange
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html(Scraping.Lost));

        // Act
        var first = await ScrapeAsync(PageOf(site));
        var second = await ScrapeAsync(PageOf(site));

        // Assert
        first.Markdown.Should().BeNullOrWhiteSpace();
        first.Warnings.Should().Equal("The page has content, but no text was found in it.");
        second.Fetch.Cache.Should().Be(CacheStatus.Miss);
        site.Paths.Count(path => path == "/").Should().Be(2);
    }

    [Fact]
    public async Task Given_A_Page_Cached_Without_Its_Text_It_Is_Told_Once_More_And_Then_Fetched()
    {
        // Arrange
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html(Scraping.Lost));

        var links = PageOf(site) with
        {
            Formats = [new LinksFormat()]
        };

        // Act
        await ScrapeAsync(links);
        var blob = await BodyBlobOfAsync(site);
        var cached = await ScrapeAsync(PageOf(site));
        var isKept = await HasBlobAsync(blob);
        var fetched = await ScrapeAsync(PageOf(site));

        // Assert
        isKept.Should().BeFalse();
        cached.Fetch.Cache.Should().Be(CacheStatus.Hit);
        cached.Warnings.Should().Equal("The page has content, but no text was found in it.");
        fetched.Fetch.Cache.Should().Be(CacheStatus.Miss);
    }

    [Fact]
    public async Task Given_A_Page_That_Has_No_Text_At_All_It_Is_No_Loss()
    {
        // Arrange
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html("<body><canvas></canvas></body>"));

        // Act
        await ScrapeAsync(PageOf(site));
        var result = await ScrapeAsync(PageOf(site));

        // Assert
        result.Fetch.Cache.Should().Be(CacheStatus.Hit);
        result.Warnings.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Page_Without_Its_Text_That_Is_Not_Stored_The_One_In_The_Cache_Stays()
    {
        // Arrange
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.InTurn(
            SiteAnswers.Html(Scraping.Page),
            SiteAnswers.Html(Scraping.Lost)));

        var fresh = PageOf(site) with
        {
            Cache = new CacheOptions
            {
                MaxAgeMs = 0,
                Store = false
            }
        };

        // Act
        await ScrapeAsync(PageOf(site));
        var lost = await ScrapeAsync(fresh);
        var kept = await ScrapeAsync(PageOf(site));

        // Assert
        lost.Warnings.Should().ContainSingle();
        kept.Markdown.Should().Contain(Scraping.Text);
        kept.Fetch.Cache.Should().Be(CacheStatus.Hit);
    }

    [Fact]
    public async Task Given_A_Selector_That_Finds_Nothing_The_Page_Stays_In_The_Cache()
    {
        // Arrange
        var site = Site();

        var narrow = PageOf(site) with
        {
            Content = new ContentOptions
            {
                Include = [".missing"]
            }
        };

        // Act
        await ScrapeAsync(narrow);
        var result = await ScrapeAsync(PageOf(site));

        // Assert
        result.Fetch.Cache.Should().Be(CacheStatus.Hit);
        result.Warnings.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_Markdown_Alone_The_Links_Of_The_Page_Are_There_For_A_Crawl()
    {
        // Arrange
        var site = Site();

        // Act
        var result = await ScrapeAsync(PageOf(site));

        // Assert
        result.Links.Should().BeNull();
        result.DiscoveredLinks.Should().Equal(site.Url("/next"));
    }

    [Fact]
    public async Task Given_A_Page_Of_20_MB_Every_Format_Of_It_Is_There()
    {
        // Arrange
        var paragraph = $"<p>{Scraping.Text} {new string('x', 1_000)}</p>";
        var html = string.Concat(Enumerable.Repeat(paragraph, 20 * 1_024 * 1_024 / paragraph.Length));
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html(html));
        var request = PageOf(site) with
        {
            Formats = [new MarkdownFormat(), new HtmlFormat(), new RawHtmlFormat(), new LinksFormat(), new ImagesFormat()]
        };

        // Act
        var result = await ScrapeAsync(request);

        // Assert
        result.RawHtml.Should().HaveLength(html.Length);
        result.Html.Should().Contain(Scraping.Text);
        result.Markdown.Should().Contain(Scraping.Text);
    }

    private Func<Task> Scrape(ScrapeRequest request) => () => ScrapeAsync(request);

    private static ScrapeRequest WithTimeout(SiteHost site) =>
        PageOf(site) with
        {
            Request = new RequestOptions
            {
                TimeoutMs = ShortMs
            }
        };

    private async Task<List<IDisposable>> TakeEverySlotAsync()
    {
        var slots = Host.Services.GetRequiredService<ScrapeSlots>();
        var limits = Host.Services.GetRequiredService<IOptionsMonitor<LimitsOptions>>();
        var taken = new List<IDisposable>();

        for (var slot = 0; slot < limits.CurrentValue.ConcurrentScrapes; slot++)
        {
            taken.Add(await slots.EnterAsync(Ct));
        }

        return taken;
    }

    private async Task<string> BodyBlobOfAsync(SiteHost site)
    {
        var id = PageQuery.Of(PageOf(site), new PageCacheOptions())!.CacheId;
        await using var session = NewSession();
        var entry = await session.LoadAsync<CachedPage>(id, Ct);

        return entry!.BodyBlob;
    }

    private async Task<bool> HasBlobAsync(string token)
    {
        await using var blob = await Host.Services
            .GetRequiredService<IBlobStore>()
            .OpenAsync(token, Ct);

        return blob is not null;
    }
}
