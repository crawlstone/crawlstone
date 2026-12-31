using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Scrape;
using Crawlstone.Engine.Scrape.Cache;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Tests.Infrastructure.LiveData.Support;
using Crawlstone.Engine.Tests.Scrape.Support;
using Crawlstone.Engine.Tests.Testing.Assertions;
using Crawlstone.Engine.Tests.Testing.Site;
using Marten;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Scrape.Cache;

public class PageSourceTests(ScrapingFixture fixture) : ScrapingTestBase(fixture)
{
    [Fact]
    public async Task Given_Ten_Callers_At_Once_The_Site_Is_Visited_Once()
    {
        // Arrange
        var gate = new TaskCompletionSource();
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Held(gate.Task, SiteAnswers.Html(Scraping.Page)));

        // Act
        var calls = Enumerable
            .Range(0, 10)
            .Select(_ => ScrapeAsync(PageOf(site)))
            .ToArray();

        gate.SetResult();
        var results = await Task.WhenAll(calls);

        // Assert
        results.Should().OnlyContain(result => result.Markdown!.Contains(Scraping.Text));
        results.Select(result => result.Id).Should().OnlyHaveUniqueItems();
        site.Paths.Should().ContainSingle(path => path == "/");
    }

    [Fact]
    public async Task Given_The_First_Of_Two_Callers_Leaves_The_Other_Gets_The_Page()
    {
        // Arrange
        var gate = new TaskCompletionSource();
        var visit = new HeldVisit(gate.Task, SiteAnswers.Html(Scraping.Page));
        var site = Fixture.Site.NewHost().Answer("/", visit.AnswerAsync);
        using var leaving = CancellationTokenSource.CreateLinkedTokenSource(Ct);

        // Act
        var first = Scraper.ScrapeAsync(PageOf(site), Member, leaving.Token);
        await visit.Arrived.WaitAsync(Ct);
        var second = ScrapeAsync(PageOf(site));

        await leaving.CancelAsync();
        var left = await Xunit.Record.ExceptionAsync(() => first);
        gate.SetResult();
        var result = await second;

        // Assert
        left.Should().BeAssignableTo<OperationCanceledException>();
        result.Markdown.Should().Contain(Scraping.Text);
        site.Paths.Should().ContainSingle(path => path == "/");
    }

    [Fact]
    public async Task Given_The_Last_Caller_Leaves_The_Visit_Stops_And_The_Next_One_Starts_Another()
    {
        // Arrange
        var visit = new HeldVisit();
        var answers = SiteAnswers.InTurn(visit.AnswerAsync, SiteAnswers.Html(Scraping.Page));
        var site = Fixture.Site.NewHost().Answer("/", answers);
        using var leaving = CancellationTokenSource.CreateLinkedTokenSource(Ct);

        // Act
        var first = Scraper.ScrapeAsync(PageOf(site), Member, leaving.Token);
        await visit.Arrived.WaitAsync(Ct);
        await leaving.CancelAsync();
        await Xunit.Record.ExceptionAsync(() => first);
        var next = await ScrapeAsync(PageOf(site));

        // Assert
        next.Markdown.Should().Contain(Scraping.Text);
        await visit.Left.WaitAsync(Timeouts.Tracked, TimeProvider.System, Ct);
    }

    [Fact]
    public async Task Given_A_Shared_Fetch_That_Ran_Out_Of_Time_Whoever_Has_Time_Left_Fetches_Again()
    {
        // Arrange
        var visit = new HeldVisit();
        var answers = SiteAnswers.InTurn(visit.AnswerAsync, SiteAnswers.Html(Scraping.Page));
        var site = Fixture.Site.NewHost().Answer("/", answers);
        var pages = Host.Services.GetRequiredService<PageSource>();
        using var brief = DeadlineOf(Timeouts.ShortFetch);
        using var ample = DeadlineOf(Timeouts.Fetch);

        // Act
        var first = pages.GetAsync(PageOf(site), new FetchCounts(new ActionProgress()), brief, Ct);
        await visit.Arrived.WaitAsync(Ct);
        var second = pages.GetAsync(PageOf(site), new FetchCounts(new ActionProgress()), ample, Ct);
        await Xunit.Record.ExceptionAsync(() => first);
        var page = await second;

        // Assert
        page.Outcome.Page.StatusCode.Should().Be(200);
        site.Paths.Count(path => path == "/").Should().Be(2);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Given_A_Page_That_Never_Comes_The_Timeout_Tells_What_Was_Tried(bool isAlone)
    {
        // Arrange
        var site = Fixture.Site.NewHost().Answer("/", new HeldVisit().AnswerAsync);
        var pages = Host.Services.GetRequiredService<PageSource>();
        var headers = isAlone
            ? new Dictionary<string, string> { ["X-Caller"] = "caller" }
            : [];
        var request = PageOf(site) with
        {
            Request = new RequestOptions { Headers = headers }
        };
        using var deadline = DeadlineOf(Timeouts.ShortFetch);

        // Act
        var failure = await Xunit.Record.ExceptionAsync(
            () => pages.GetAsync(request, new FetchCounts(new ActionProgress()), deadline, Ct));

        // Assert
        var attempts = ((FetchException)failure!).Attempts;
        attempts.Should().ContainSingle();
        attempts[0].Outcome.Should().Be(AttemptOutcome.Failed);
        attempts[0].Rung.Should().Be(FetchRung.Http);
    }

    [Fact]
    public async Task Given_A_Page_That_Comes_Right_After_The_Time_It_Tells_What_Was_Tried()
    {
        // Arrange
        using var deadline = DeadlineOf(Timeouts.ShortFetch);
        var fetcher = new LateFetcher(Host.Services.GetRequiredService<IPageFetcher>(), deadline.Token);
        var cache = ActivatorUtilities.CreateInstance<PageCache>(Host.Services, new HangingBlobs());
        var pages = ActivatorUtilities.CreateInstance<PageSource>(
            Host.Services, fetcher, cache, new PageFlights(cache));

        // Act
        var page = await pages.GetAsync(PageOf(Site()), new FetchCounts(new ActionProgress()), deadline, Ct);

        // Assert
        deadline.HasPassed.Should().BeTrue();
        page.Outcome.Attempts.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_Less_Time_Than_The_Fetch_It_Joined_A_Request_Ends_With_Its_Own()
    {
        // Arrange
        var visit = new HeldVisit();
        var site = Fixture.Site.NewHost().Answer("/", visit.AnswerAsync);
        var time = new FakeTimeProvider();
        var pages = ActivatorUtilities.CreateInstance<PageSource>(Host.Services, new NetworkClock(time));
        using var leaving = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        using var ample = DeadlineOf(Timeouts.Fetch);
        using var brief = new Deadline(Timeouts.ShortFetch, new NetworkClock(time), Ct);
        var first = pages.GetAsync(PageOf(site), new FetchCounts(new ActionProgress()), ample, leaving.Token);
        await visit.Arrived.WaitAsync(Ct);
        var second = pages.GetAsync(PageOf(site), new FetchCounts(new ActionProgress()), brief, Ct);

        // Act
        time.Advance(Timeouts.ShortFetch);
        var ended = await Xunit.Record.ExceptionAsync(() => second.WaitAsync(Timeouts.Tracked, TimeProvider.System, Ct));
        await leaving.CancelAsync();

        // Assert
        ended.Should().BeAssignableTo<OperationCanceledException>();
        first.IsCompletedSuccessfully.Should().BeFalse();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Given_A_Caller_That_Leaves_Nobody_Waits_For_A_Last_Word(bool isAlone)
    {
        // Arrange
        var visit = new HeldVisit();
        var site = Fixture.Site.NewHost().Answer("/", visit.AnswerAsync);
        var pages = Host.Services.GetRequiredService<PageSource>();
        var headers = isAlone
            ? new Dictionary<string, string> { ["X-Caller"] = "caller" }
            : [];
        var request = PageOf(site) with
        {
            Request = new RequestOptions { Headers = headers }
        };
        using var leaving = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        using var deadline = new Deadline(
            Timeouts.Fetch, Host.Services.GetRequiredService<NetworkClock>(), leaving.Token);
        var page = pages.GetAsync(request, new FetchCounts(new ActionProgress()), deadline, leaving.Token);
        await visit.Arrived.WaitAsync(Ct);

        // Act
        await leaving.CancelAsync();
        var left = await Xunit.Record.ExceptionAsync(() => page);
        await visit.Left.WaitAsync(Timeouts.Tracked, TimeProvider.System, Ct);

        // Assert
        left.Should().BeAssignableTo<OperationCanceledException>();
    }

    [Fact]
    public async Task Given_A_Shared_Fetch_Cut_Short_Whoever_Has_Time_Left_Gets_The_Whole_Page()
    {
        // Arrange
        var gate = new TaskCompletionSource();
        var visit = new HeldVisit(gate.Task, SiteAnswers.Html(""));
        var answers = SiteAnswers.InTurn(visit.AnswerAsync, SiteAnswers.Html(Scraping.Page));
        var site = Fixture.Site.NewHost().Answer("/", answers);
        var pages = Host.Services.GetRequiredService<PageSource>();
        using var brief = DeadlineOf(Timeouts.ShortFetch * 4);
        using var ample = DeadlineOf(Timeouts.Fetch);

        // Act
        var first = pages.GetAsync(PageOf(site), new FetchCounts(new ActionProgress()), brief, Ct);
        await visit.Arrived.WaitAsync(Ct);
        var second = pages.GetAsync(PageOf(site), new FetchCounts(new ActionProgress()), ample, Ct);
        gate.SetResult();
        var cut = await first;
        var whole = await second;

        // Assert
        cut.Outcome.Page.Body.Should().BeEmpty();
        whole.Outcome.Page.Body.Should().NotBeEmpty();
    }

    [Fact]
    public async Task Given_A_Shared_Fetch_That_Failed_For_Lack_Of_Time_Whoever_Has_More_Fetches_Again()
    {
        // Arrange
        var gate = new TaskCompletionSource();
        var visit = new HeldVisit(gate.Task, SiteAnswers.CutShort());
        var answers = SiteAnswers.InTurn(visit.AnswerAsync, SiteAnswers.Html(Scraping.Page));
        var site = Fixture.Site.NewHost().Answer("/", answers);
        var pages = Host.Services.GetRequiredService<PageSource>();
        using var brief = DeadlineOf(Timeouts.ShortFetch * 4);
        using var ample = DeadlineOf(Timeouts.Fetch);

        // Act
        var first = pages.GetAsync(PageOf(site), new FetchCounts(new ActionProgress()), brief, Ct);
        await visit.Arrived.WaitAsync(Ct);
        var second = pages.GetAsync(PageOf(site), new FetchCounts(new ActionProgress()), ample, Ct);
        gate.SetResult();
        var failure = await Xunit.Record.ExceptionAsync(() => first);
        var page = await second;

        // Assert
        ((CrawlstoneException)failure!).Error.Code.Should().Be(ErrorCode.ConnectionFailed);
        page.Outcome.Page.StatusCode.Should().Be(200);
    }

    [Fact]
    public async Task Given_A_Shared_Fetch_That_Failed_Whoever_Has_No_More_Time_Gets_The_Failure()
    {
        // Arrange
        var gate = new TaskCompletionSource();
        var visit = new HeldVisit(gate.Task, SiteAnswers.CutShort());
        var answers = SiteAnswers.InTurn(visit.AnswerAsync, SiteAnswers.Html(Scraping.Page));
        var site = Fixture.Site.NewHost().Answer("/", answers);
        var pages = Host.Services.GetRequiredService<PageSource>();
        using var brief = DeadlineOf(Timeouts.ShortFetch * 4);
        using var alike = DeadlineOf(Timeouts.ShortFetch * 4);

        // Act
        var first = pages.GetAsync(PageOf(site), new FetchCounts(new ActionProgress()), brief, Ct);
        await visit.Arrived.WaitAsync(Ct);
        var second = pages.GetAsync(PageOf(site), new FetchCounts(new ActionProgress()), alike, Ct);
        gate.SetResult();
        await Xunit.Record.ExceptionAsync(() => first);
        var failure = await Xunit.Record.ExceptionAsync(() => second);

        // Assert
        ((CrawlstoneException)failure!).Error.Code.Should().Be(ErrorCode.ConnectionFailed);
        site.Paths.Should().ContainSingle(path => path == "/");
    }

    [Fact]
    public async Task Given_A_Caller_With_Less_Time_It_Leaves_The_Shared_Fetch_Alone()
    {
        // Arrange
        var gate = new TaskCompletionSource();
        var visit = new HeldVisit(gate.Task, SiteAnswers.Html(Scraping.Page));
        var site = Fixture.Site.NewHost().Answer("/", visit.AnswerAsync);
        var hurried = PageOf(site) with
        {
            Request = new RequestOptions
            {
                TimeoutMs = 1_000
            }
        };

        // Act
        var first = ScrapeAsync(PageOf(site));
        await visit.Arrived.WaitAsync(Ct);
        await ((Func<Task>)(() => ScrapeAsync(hurried))).Assert.FailsWithAsync(ErrorCode.Timeout);
        gate.SetResult();
        var result = await first;

        // Assert
        result.Markdown.Should().Contain(Scraping.Text);
        site.Paths.Should().ContainSingle(path => path == "/");
    }

    [Fact]
    public async Task Given_One_Of_Two_Callers_That_Lets_The_Page_Be_Stored_It_Is_Stored()
    {
        // Arrange
        var gate = new TaskCompletionSource();
        var visit = new HeldVisit(gate.Task, SiteAnswers.Html(Scraping.Page));
        var site = Fixture.Site.NewHost().Answer("/", visit.AnswerAsync);
        var unstored = PageOf(site) with
        {
            Cache = new CacheOptions
            {
                Store = false
            }
        };

        // Act
        var first = ScrapeAsync(unstored);
        await visit.Arrived.WaitAsync(Ct);
        var second = ScrapeAsync(PageOf(site));
        gate.SetResult();
        await Task.WhenAll(first, second);
        var next = await ScrapeAsync(PageOf(site));

        // Assert
        next.Fetch.Cache.Should().Be(CacheStatus.Hit);
        site.Paths.Should().ContainSingle(path => path == "/");
    }

    [Fact]
    public async Task Given_A_Parameter_That_Tracks_The_Caller_The_Shared_Page_Does_Not_Know_It()
    {
        // Arrange
        var site = Fixture.Site.NewHost().Answer("/", context =>
            SiteAnswers.Html($"<p>{Scraping.Text} {context.Request.QueryString}</p>")(context));

        var request = new ScrapeRequest
        {
            Url = site.Url($"/?a=1&mc_eid={Scraping.Secret}")
        };

        // Act
        var result = await ScrapeAsync(request);

        // Assert
        result.Url.Should().Be(request.Url);
        result.FinalUrl.Should().Be(site.Url("/?a=1"));
        result.Markdown.Should().Contain("?a=1");
        result.Markdown.Should().NotContain(Scraping.Secret);
    }

    [Fact]
    public async Task Given_A_Site_That_Fails_The_Next_Request_Tries_Again()
    {
        // Arrange
        var answers = SiteAnswers.InTurn(SiteAnswers.CutShort(), SiteAnswers.Html(Scraping.Page));
        var site = Fixture.Site.NewHost().Answer("/", answers);

        // Act
        var failure = await Xunit.Record.ExceptionAsync(() => ScrapeAsync(PageOf(site)));
        var next = await ScrapeAsync(PageOf(site));

        // Assert
        failure.Should().NotBeNull();
        next.Markdown.Should().Contain(Scraping.Text);
    }

    [Fact]
    public async Task Given_A_Cache_Without_A_Database_The_Page_Arrives_And_The_Failure_Is_Logged()
    {
        // Arrange
        var logger = new WarningRecorder<PageCache>();
        await using var store = DocumentStore.For("Host=127.0.0.1;Port=1;Database=none;Username=none;Timeout=1");
        var cache = ActivatorUtilities.CreateInstance<PageCache>(Host.Services, store, logger);
        var pages = SourceWith(cache);
        using var deadline = DeadlineOf(Timeouts.Fetch);

        // Act
        var page = await pages.GetAsync(PageOf(Site()), new FetchCounts(new ActionProgress()), deadline, Ct);

        // Assert
        page.Cache.Should().Be(CacheStatus.Miss);
        page.Outcome.Page.StatusCode.Should().Be(200);
        logger.Warned.IsCompleted.Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_Cache_That_Hangs_As_It_Writes_A_Page_Within_Its_Time_Still_Arrives()
    {
        // Arrange
        var cache = ActivatorUtilities.CreateInstance<PageCache>(Host.Services, new HangingBlobs());
        var pages = SourceWith(cache);
        using var deadline = DeadlineOf(Timeouts.ShortFetch * 4);

        // Act
        var page = await pages.GetAsync(PageOf(Site()), new FetchCounts(new ActionProgress()), deadline, Ct);

        // Assert
        page.Outcome.Page.StatusCode.Should().Be(200);
        deadline.HasPassed.Should().BeFalse();
    }

    private PageSource SourceWith(PageCache cache) =>
        ActivatorUtilities.CreateInstance<PageSource>(Host.Services, cache, new PageFlights(cache));

    private Deadline DeadlineOf(TimeSpan limit) =>
        new(limit, Host.Services.GetRequiredService<NetworkClock>(), Ct);
}
