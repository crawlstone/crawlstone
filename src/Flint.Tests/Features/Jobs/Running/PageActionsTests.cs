using Flint.Features.Fetching;
using Flint.Features.Jobs;
using Flint.Features.Jobs.Events;
using Flint.Features.Jobs.Requests;
using Flint.Features.Jobs.Running;
using Flint.Features.Scraping;
using Flint.Infrastructure.Errors;
using Flint.Tests.Features.Jobs.Support;
using Flint.Tests.Testing.Site;
using Microsoft.Extensions.DependencyInjection;

namespace Flint.Tests.Features.Jobs.Running;

// A form a page's actions send is sent once, whatever happens to the page or to Flint
public class PageActionsTests(JobsFixture fixture) : JobsTestBase(fixture)
{
    private static readonly FlintError Lost = new(ErrorCode.ConnectionFailed, "The connection broke off.");

    private IPageRunner Runner => Service<IPageRunner>();

    private IPageRunner Another => Fixture.Other.Services.GetRequiredService<IPageRunner>();

    [Fact]
    public async Task Given_A_Page_That_Fails_After_Its_Actions_Began_It_Is_Not_Tried_Again()
    {
        // Arrange
        var site = NewSite();
        site.Act = Begin;
        site.Answer = (_, _) => throw new FlintException(Lost);

        // Act
        var id = await StartAsync(WithActions(site));
        await WaitForEndAsync(id);
        var pages = await PagesOfAsync(id);

        // Assert
        site.Visits.Should().ContainSingle();
        pages[0].State.Should().Be(JobPageState.Failed);
        pages[0].Error.Should().Be(Lost.Message);
    }

    [Fact]
    public async Task Given_A_Page_That_Fails_Before_Its_Actions_Began_It_Gets_Its_Second_Try()
    {
        // Arrange
        var site = NewSite();
        site.Answer = (request, _) => site.Visits.Count == 1
            ? throw new FlintException(Lost)
            : Task.FromResult(ScriptedSite.PageOf(request.Url));

        // Act
        var id = await StartAsync(WithActions(site));
        var job = await WaitForEndAsync(id);

        // Assert
        job.Completed.Should().Be(1);
        site.Visits.Should().HaveCount(2);
    }

    [Fact]
    public async Task Given_Flint_Stopped_After_The_Actions_Began_The_Page_Fails_With_The_Reason()
    {
        // Arrange
        var site = NewSite();
        site.Act = Begin;
        var page = await GivenStoppedPageAsync(site);

        // Act
        await Runner.RunAsync(page, Ct);
        var pages = await PagesOfAsync(page.JobId);

        // Assert
        site.Visits.Should().ContainSingle();
        pages[0].State.Should().Be(JobPageState.Failed);
        pages[0].Error.Should().Contain("Its actions may have run");
    }

    [Fact]
    public async Task Given_Flint_Stopped_Before_The_Actions_Began_The_Page_Runs_Afterwards()
    {
        // Arrange
        var site = NewSite();
        var page = await GivenStoppedPageAsync(site);

        // Act
        await Runner.RunAsync(page, Ct);
        var pages = await PagesOfAsync(page.JobId);

        // Assert
        site.Visits.Should().HaveCount(2);
        pages[0].State.Should().Be(JobPageState.Completed);
    }

    [Fact]
    public async Task Given_Two_Instances_That_Run_The_Same_Page_The_Site_Sees_One_Visit()
    {
        // Arrange
        var held = new HeldPages(2);
        var site = NewSite();
        site.Act = Begin;
        site.Answer = held.AnswerAsync;
        var page = await GivenPageAsync(site);

        // Act
        var here = Runner.RunAsync(page, Ct);
        var there = Another.RunAsync(page, Ct);
        await Task.WhenAny(here, there, held.Arrived);
        held.Open();
        await Task.WhenAll(here, there);
        var pages = await PagesOfAsync(page.JobId);

        // Assert
        site.Visits.Should().ContainSingle();
        pages[0].State.Should().NotBe(JobPageState.Dispatched);
    }

    [Fact]
    public async Task Given_Two_Instances_That_Claim_The_Same_Page_Only_One_Gets_It()
    {
        // Arrange
        var actions = Service<PageActions>();
        var page = await GivenPageAsync(NewSite());

        // Act
        var claims = await Task.WhenAll(
            actions.TryClaimAsync(page.PageId, Ct),
            Fixture.Other.Services.GetRequiredService<PageActions>().TryClaimAsync(page.PageId, Ct));

        // Assert
        claims.Should().BeEquivalentTo([true, false]);
    }

    [Fact]
    public async Task Given_A_Result_That_Can_Not_Be_Saved_The_Actions_Do_Not_Run_For_It_Again()
    {
        // Arrange
        var site = NewSite();
        site.Act = Begin;
        site.Answer = (_, _) => throw new IOException("The disk is full.");
        var page = await GivenPageAsync(site);

        // Act
        await Record.ExceptionAsync(() => Runner.RunAsync(page, Ct));
        await Runner.RunAsync(page, Ct);
        var pages = await PagesOfAsync(page.JobId);

        // Assert
        site.Visits.Should().ContainSingle();
        pages[0].State.Should().Be(JobPageState.Failed);
    }

    [Fact]
    public async Task Given_No_Action_Began_The_Page_Has_No_Mark_While_Its_Sitemaps_Are_Read()
    {
        // Arrange
        var isRead = new TaskCompletionSource();
        var never = new TaskCompletionSource();
        var host = Fixture.Site.NewHost();
        host.Robots($"Sitemap: {host.Url("/map.xml")}");
        host.Answer("/map.xml", SiteAnswers.Tells(isRead, SiteAnswers.Held(never.Task, SiteAnswers.Status(404))));
        var page = await GivenPageAsync(host.Url("/"), StartOfCrawl(host.Url("/")));
        using var stopping = new CancellationTokenSource();

        // Act
        var running = Runner.RunAsync(page, stopping.Token);
        await isRead.Task.WaitAsync(Ct);
        var pages = await PagesOfAsync(page.JobId);
        await stopping.CancelAsync();
        await Record.ExceptionAsync(() => running);

        // Assert
        pages[0].MayHaveActed.Should().BeFalse();
        pages[0].State.Should().Be(JobPageState.Dispatched);
    }

    // It would send the page out again, and with it a form the other one has sent
    [Fact]
    public async Task Given_Another_Instance_That_Took_The_Page_Since_The_First_One_Leaves_It_Alone()
    {
        // Arrange
        var page = await GivenPageAsync(NewSite());
        await Service<PageActions>().TryClaimAsync(page.PageId, Ct);
        var outcome = new PageOutcome(Result: null, Lost, TimeSpan.Zero)
        {
            IsReleased = true
        };

        // Act
        await Finisher.FinishAsync(page.JobId, page.PageId, outcome, Ct);
        var pages = await PagesOfAsync(page.JobId);

        // Assert
        pages[0].Attempts.Should().Be(0);
        pages[0].MayHaveActed.Should().BeTrue();
        pages[0].State.Should().Be(JobPageState.Dispatched);
    }

    private static void Begin(ActionProgress progress) => progress.Begin("action 1, `click`", 0, 1);

    private static BatchRequest WithActions(ScriptedSite site) =>
        Batch(site.Url("/a")) with
        {
            Scrape = Clicking()
        };

    private static ScrapeOptions Clicking() =>
        new()
        {
            Browser = new BrowserOptions { Actions = [new ClickAction { Selector = "#send" }] }
        };

    private JobStarted StartOfCrawl(Uri url)
    {
        var crawl = new CrawlRequest
        {
            Url = url,
            Scrape = Clicking()
        };

        return Service<JobRequests>().Seal(crawl, keyId: null);
    }

    // Another instance worked on it and stopped in order, while the page didn't answer
    private async Task<ScrapeJobPage> GivenStoppedPageAsync(ScriptedSite site)
    {
        var held = new HeldPages(1);
        var answer = site.Answer;
        site.Answer = held.AnswerAsync;
        var page = await GivenPageAsync(site);
        using var stopping = new CancellationTokenSource();

        var running = Another.RunAsync(page, stopping.Token);
        await held.Arrived.WaitAsync(Ct);
        await stopping.CancelAsync();
        await Record.ExceptionAsync(() => running);
        site.Answer = answer;

        return page;
    }

    // Of a job that waits for this page, with no message about it
    private Task<ScrapeJobPage> GivenPageAsync(ScriptedSite site)
    {
        var request = WithActions(site);
        var started = Service<JobRequests>().Seal(request, BatchUrls.Of(request.Urls), keyId: null);

        return GivenPageAsync(new Uri(request.Urls[0]), started);
    }

    private async Task<ScrapeJobPage> GivenPageAsync(Uri url, JobStarted started)
    {
        await Given(started);

        var page = new JobPage
        {
            Id = Guid.CreateVersion7(Fixture.Clock.GetUtcNow()),
            JobId = AggregateId,
            Ordinal = 1,
            Url = url,
            UrlKey = PageKey.Of(url),
            State = JobPageState.Dispatched
        };

        var progress = new JobProgress
        {
            Id = AggregateId,
            Discovered = 1,
            Dispatched = 1,
            LastProgressAt = Fixture.Clock.GetUtcNow()
        };

        await using var session = NewSession();
        session.Store(page);
        session.Store(progress);
        await session.SaveChangesAsync(Ct);

        return new ScrapeJobPage(AggregateId, page.Id);
    }
}
