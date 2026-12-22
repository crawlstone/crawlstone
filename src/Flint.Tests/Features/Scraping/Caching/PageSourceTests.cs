using Flint.Features.Fetching;
using Flint.Features.Scraping;
using Flint.Features.Scraping.Caching;
using Flint.Infrastructure.Blobs;
using Flint.Tests.Features.Scraping.Support;
using Flint.Tests.Infrastructure.Live.Support;
using Flint.Tests.Testing.Site;
using Marten;
using Microsoft.Extensions.DependencyInjection;

namespace Flint.Tests.Features.Scraping.Caching;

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
        var first = pages.GetAsync(PageOf(site), brief);
        await visit.Arrived.WaitAsync(Ct);
        var second = pages.GetAsync(PageOf(site), ample);
        await Xunit.Record.ExceptionAsync(() => first);
        var page = await second;

        // Assert
        page.Outcome.Page.StatusCode.Should().Be(200);
        site.Paths.Count(path => path == "/").Should().Be(2);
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
        var page = await pages.GetAsync(PageOf(Site()), deadline);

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
        var page = await pages.GetAsync(PageOf(Site()), deadline);

        // Assert
        page.Outcome.Page.StatusCode.Should().Be(200);
        deadline.HasPassed.Should().BeFalse();
    }

    private PageSource SourceWith(PageCache cache) =>
        ActivatorUtilities.CreateInstance<PageSource>(Host.Services, cache, new PageFlights(cache));

    private Deadline DeadlineOf(TimeSpan limit) =>
        new(limit, Host.Services.GetRequiredService<NetworkClock>(), Ct);
}
