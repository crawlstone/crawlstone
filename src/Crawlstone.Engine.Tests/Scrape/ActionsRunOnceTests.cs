using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Chrome;
using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Scrape;
using Crawlstone.Engine.Scrape.Cache;
using Crawlstone.Engine.Scrape.Files;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Scrape.Results;
using Crawlstone.Engine.Scrape.Runs;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Scrape.Support;
using Crawlstone.Engine.Tests.Testing.Assertions;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Microsoft.Playwright;

namespace Crawlstone.Engine.Tests.Scrape;

// Every way a fetch starts over, each after a form was sent and with a proxy at hand to go on with
public sealed class ActionsRunOnceTests(ActionFixture fixture)
    : TestBase(fixture), IClassFixture<ActionFixture>, IAsyncDisposable
{
    private const string Began = "actions[1] (click `#next`)";

    private readonly TestSocksProxy _spare = new();

    private static Caller Member => new(CallerKind.User, null, "Anna Gruber");

    private static PageAction Send => new ClickAction { Selector = "#send" };

    private static PageAction Next => new ClickAction { Selector = "#next" };

    private IScraper Scraper => Host.Services.GetRequiredService<IScraper>();

    private TestProxies Proxies => ((ActionFixture)Fixture).Proxies;

    private BrowserPool Pool => Host.Services.GetRequiredService<BrowserPool>();

    [Fact]
    public async Task Given_A_Page_That_Refuses_Crawlstone_After_The_Form_The_Refusal_Is_The_Answer()
    {
        // Arrange
        var site = FormSite().Answer("/order", SiteAnswers.Html(FormPage.Challenge, 403));
        Proxies.Add(site.Name, _spare.Address);

        // Act
        var result = await ScrapeAsync(With(site, Send, new ScriptAction { Source = "1 + 1" }));

        // Assert
        site.Forms.Should().Be(1);
        _spare.Targets.Should().BeEmpty();
        result.StatusCode.Should().Be(403);
        result.Actions!.Scripts.Should().ContainSingle();
        result.Warnings.Should().Contain("The site refused automated access.");
        result.Fetch.Attempts.Select(attempt => attempt.Rung).Should().Equal(FetchRung.Browser);
    }

    [Fact]
    public async Task Given_A_Navigation_That_Breaks_After_The_Form_The_Request_Fails()
    {
        // Arrange
        var site = FormSite().Answer("/next", SiteAnswers.Reset());
        Proxies.Add(site.Name, _spare.Address);

        // Act
        var scrape = () => ScrapeAsync(With(site, Send, Next));

        // Assert
        var error = await scrape.Assert.FailsWithAsync(ErrorCode.ConnectionFailed);
        site.Forms.Should().Be(1);
        error.Message.Should().EndWith($". It happened during {Began}. 1 of 2 actions had run.");
        _spare.Targets.Should().BeEmpty();
    }

    [Theory]
    [InlineData("http")]
    [InlineData("https")]
    [InlineData("https over HTTP/1.1")]
    public async Task Given_A_Form_Whose_Answer_Breaks_Off_Not_Even_Chrome_Sends_It_Again(string way)
    {
        // Arrange
        var site = FormSite().Answer("/order", SiteAnswers.Reset());
        Proxies.Add(site.Name, _spare.Address);
        var request = With(site, Send) with
        {
            Url = way switch
            {
                "http" => site.Url("/"),
                "https" => site.SecureUrl("/"),
                _ => site.OldSecureUrl("/")
            },
            Request = new RequestOptions { SkipTlsVerification = true }
        };

        // Act
        var scrape = () => ScrapeAsync(request);

        // Assert
        var error = await scrape.Assert.FailsWithAsync(ErrorCode.ConnectionFailed);
        site.Forms.Should().Be(1);
        error.Message.Should().EndWith(". It happened during actions[0] (click `#send`).");
    }

    [Fact]
    public async Task Given_A_Proxy_That_Dies_After_The_Form_The_Next_One_Is_Not_Taken()
    {
        // Arrange
        const byte refused = 5;
        await using var dying = new TestSocksProxy();
        var site = FormSite().Answer("/order", context =>
        {
            dying.Answer = refused;
            return SiteAnswers.Html(FormPage.Sent)(context);
        });
        Proxies.Add(site.Name, dying.Address, _spare.Address);
        var request = With(site, Send, Next) with
        {
            Request = new RequestOptions { Proxy = ProxyUse.Always }
        };

        // Act
        var scrape = () => ScrapeAsync(request);

        // Assert
        await scrape.Assert.FailsWithAsync(ErrorCode.ConnectionFailed);
        site.Forms.Should().Be(1);
        _spare.Targets.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Chrome_That_Ends_After_The_Form_The_Next_One_Does_Not_Start_Over()
    {
        // Arrange
        using var other = await Pool.LeaseAsync(Egress.Direct, new BrowserNewContextOptions(), Ct);
        var site = FormSite().Answer("/next", context =>
        {
            other.Chrome.Identity.Kill();
            return SiteAnswers.Held(new TaskCompletionSource().Task, SiteAnswers.Status(200))(context);
        });

        // Act
        var scrape = () => ScrapeAsync(With(site, Send, Next));

        // Assert
        var error = await scrape.Assert.FailsWithAsync(ErrorCode.Unprocessable);
        site.Forms.Should().Be(1);
        error.Message.Should().Be(
            $"Chrome ended while it had the page. It happened during {Began}. 1 of 2 actions had run.");
    }

    [Fact]
    public async Task Given_No_Time_Left_After_The_Form_The_Failure_Is_No_Timeout_To_Try_Again_After()
    {
        // Arrange
        var slow = new ScriptAction { Source = "fetch('/slow')" };
        var clock = new FakeTimeProvider();
        var fetcher = ActivatorUtilities.CreateInstance<PageFetcher>(Host.Services, new NetworkClock(clock));
        var source = ActivatorUtilities.CreateInstance<PageSource>(Host.Services, fetcher);
        var scraper = ActivatorUtilities.CreateInstance<Scraper>(Host.Services, source);
        var site = FormSite().Answer("/slow", context =>
        {
            clock.Advance(TimeSpan.FromHours(1));
            return SiteAnswers.Silent()(context);
        });

        // Act
        var scrape = () => scraper.ScrapeAsync(With(site, Send, slow), Member, Ct);

        // Assert
        var error = await scrape.Assert.FailsWithAsync(ErrorCode.Unprocessable);
        site.Forms.Should().Be(1);
        error.Message.Should().Be(
            "The page was not ready within 60 seconds. It happened during actions[1] (script). 1 of 2 actions had run.");
    }

    [Fact]
    public async Task Given_No_Time_Left_To_Read_The_Page_The_Failure_Is_No_Timeout_Either()
    {
        // Arrange
        var site = FormSite();
        var clock = new FakeTimeProvider();
        var scraper = ActivatorUtilities.CreateInstance<Scraper>(
            Host.Services, new StalledReader(clock), new NetworkClock(clock));

        // Act
        var scrape = () => scraper.ScrapeAsync(With(site, Send), Member, Ct);

        // Assert
        var error = await scrape.Assert.FailsWithAsync(ErrorCode.Unprocessable);
        site.Forms.Should().Be(1);
        error.Message.Should().Be("The page was not ready within 60 seconds. 1 of 1 actions had run.");
    }

    [Fact]
    public async Task Given_Files_That_Cannot_Be_Stored_The_Failure_Is_None_Of_The_Server()
    {
        // Arrange
        var files = ActivatorUtilities.CreateInstance<ResultFiles>(Host.Services, new FailingBlobs());
        var scraper = ActivatorUtilities.CreateInstance<Scraper>(Host.Services, files);

        // Act
        var scrape = () => scraper.ScrapeAsync(With(FormSite(), Send, new ScreenshotAction()), Member, Ct);

        // Assert
        var error = await scrape.Assert.FailsWithAsync(ErrorCode.Unprocessable);
        error.Message.Should().Be("The request failed unexpectedly. 2 of 2 actions had run.");
    }

    [Fact]
    public async Task Given_A_Caller_That_Leaves_The_Scrape_Is_Cancelled_And_Not_Failed()
    {
        // Arrange
        using var leaving = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var sent = new TaskCompletionSource();
        var site = FormSite().Answer("/order", SiteAnswers.Opens(sent));
        var request = With(site, Send, new WaitAction { Milliseconds = 30_000 });
        var scraping = Scraper.ScrapeAsync(request, Member, leaving.Token);

        // Act
        await sent.Task.WaitAsync(Ct);
        await leaving.CancelAsync();
        var scrape = () => scraping;

        // Assert
        await scrape.Should().ThrowAsync<OperationCanceledException>();
    }

    private SiteHost FormSite() =>
        Fixture.Site.NewHost()
            .Answer("/", SiteAnswers.Html(FormPage.Html))
            .Answer("/order", SiteAnswers.Html(FormPage.Sent));

    private static ScrapeRequest With(SiteHost site, params PageAction[] actions) =>
        new()
        {
            Url = site.Url("/"),
            Browser = new BrowserOptions { Actions = actions }
        };

    private Task<ScrapeResult> ScrapeAsync(ScrapeRequest request) => Scraper.ScrapeAsync(request, Member, Ct);

    public ValueTask DisposeAsync() => _spare.DisposeAsync();
}
