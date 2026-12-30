using System.Collections.Concurrent;
using Crawlstone.Engine.Extraction.Places;
using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Jobs.Crawls;
using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Jobs.Projections;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.Runs;
using Crawlstone.Engine.Map.Requests;
using Crawlstone.Engine.Tests.Jobs.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Jobs.Runs;

public class VisitsTests(JobsFixture fixture) : JobsTestBase(fixture)
{
    private const string OneFile = "<sitemapindex><sitemap><loc>/1.txt</loc></sitemap>"
        + "<sitemap><loc>/2.txt</loc></sitemap></sitemapindex>";

    [Fact]
    public async Task Given_A_Start_That_Waits_For_Its_Sitemap_Its_Start_Does_Not_Count()
    {
        // Arrange
        var held = new HeldPages(1);
        var host = Fixture.Site.NewHost().Robots("User-agent: *\nCrawl-delay: 1\nSitemap: /sitemap.xml");
        host.Answer("/", held.Held(SiteAnswers.Html("<p>Zirbenholz")));
        host.Answer("/sitemap.xml", SiteAnswers.Text(host.Url("/listed").AbsoluteUri));
        host.Answer("/listed", SiteAnswers.Html("<p>Zirbenholz"));
        var id = await StartAsync(WithSitemaps(host));
        await held.Arrived.WaitAsync(Ct);

        // Act
        var next = Service<HostPace>().EnterAsync(host.Url("/"), new RequestOptions(), Ct);
        held.Open();
        var turn = await next.WaitAsync(Ct);
        var waiting = await PagesOfAsync(id);
        turn!.Dispose();
        var job = await WaitForEndAsync(id);
        var ended = await PagesOfAsync(id);

        // Assert
        job.Completed.Should().Be(2);
        waiting[0].Starts.Should().Be(0);
        waiting[0].State.Should().Be(JobPageState.Dispatched);
        ended.Should().OnlyContain(page => page.Starts == 0);
    }

    [Fact]
    public async Task Given_A_Start_That_May_Have_Ended_Crawlstone_Only_Its_First_Sitemap_File_Goes_Alone()
    {
        // Arrange
        using var slots = ActivatorUtilities.CreateInstance<PageSlots>(Fixture.Other.Services);
        var running = new ConcurrentDictionary<string, int>();
        var held = new HeldPages(1);
        var host = Fixture.Site.NewHost().Robots("User-agent: *\nSitemap: /sitemap.xml");
        host.Answer("/", SiteAnswers.InTurn(
            held.Held(SiteAnswers.Html("<p>Zirbenholz")),
            SiteAnswers.Html("<p>Zirbenholz")));
        host.Answer("/sitemap.xml", WithAnother(SiteAnswers.Text(OneFile)));
        host.Answer("/1.txt", WithAnother(SiteAnswers.Text("")));
        host.Answer("/2.txt", WithAnother(SiteAnswers.Text("")));
        var id = await StartAsync(WithSitemaps(host));
        await held.Arrived.WaitAsync(Ct);
        var start = (await PagesOfAsync(id))[0];

        // Act
        await RunnerWith(slots).RunAsync(new ScrapeJobPage(id, start.Id), Ct);
        held.Open();

        // Assert
        start.Starts.Should().Be(1);
        running["/sitemap.xml"].Should().Be(1);
        running["/1.txt"].Should().Be(2);
        running["/2.txt"].Should().Be(2);

        RequestDelegate WithAnother(RequestDelegate answer) =>
            async context =>
            {
                running[context.Request.Path.Value!] = await CountWithAnotherAsync(slots);
                await answer(context);
            };
    }

    [Fact]
    public async Task Given_A_Page_That_Waits_To_Run_Alone_The_Host_Is_Free_For_The_Others()
    {
        // Arrange
        var host = Fixture.Site.NewHost().Robots("User-agent: *\nCrawl-delay: 1");
        host.Answer("/", SiteAnswers.Html("<p>Zirbenholz"));
        var id = await StartAsync(Crawl(host.Url("/").AbsoluteUri));
        await WaitForEndAsync(id);
        var work = await WorkOfAsync(id);
        var request = new RequestOptions();
        using var leaving = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        using var reservation = await Service<PageSlots>().ReserveAloneAsync(Ct);

        // Act
        var suspect = Service<Visits>().EnterAsync(work, work.Page.Url, request, isAlone: true, leaving.Token);
        using var turn = await Service<HostPace>().EnterAsync(work.Page.Url, request, Ct).WaitAsync(Ct);
        await leaving.CancelAsync();

        // Assert
        turn.Should().NotBeNull();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => suspect);
    }

    [Fact]
    public async Task Given_No_Room_For_A_Model_The_Next_Page_Of_The_Slow_Host_Waits_No_Gap()
    {
        // Arrange
        var gap = TimeSpan.FromSeconds(30);
        var host = Fixture.Site.NewHost().Robots("User-agent: *\nCrawl-delay: 30");
        host.Answer("/", SiteAnswers.Html("<p>Zirbenholz"));
        var id = await StartAsync(Batch(NewSite().Url("/a")));
        await WaitForEndAsync(id);
        var work = await WorkOfAsync(id);
        var request = new RequestOptions();
        var room = Service<ModelRoom>();
        var taken = new List<IDisposable>();
        while (room.TryEnterFromSlowHost(owner: null) is { } place) taken.Add(place);
        using var leaving = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var first = await Service<HostPace>().EnterAsync(host.Url("/"), request, Ct);

        // Act
        var model = Service<Visits>()
            .EnterForModelAsync(work, host.Url("/"), request, isAlone: false, leaving.Token);
        var plain = Service<HostPace>().EnterAsync(host.Url("/"), request, Ct);
        var start = Service<NetworkClock>().Now;
        first!.ReturnUnused();
        using var turn = await plain.WaitAsync(Ct);
        var waited = Service<NetworkClock>().Since(start);
        await leaving.CancelAsync();
        await Record.ExceptionAsync(() => model);
        taken.ForEach(place => place.Dispose());

        // Assert
        waited.Should().BeLessThan(gap);
    }

    [Fact]
    public async Task Given_A_Visit_That_Many_End_At_Once_Its_Start_Is_Taken_Back_Once()
    {
        // Arrange
        var id = await StartAsync(Batch(NewSite().Url("/a")));
        await WaitForEndAsync(id);
        var work = await WorkOfAsync(id);
        var visit = await Service<Visits>()
            .EnterAsync(work, work.Page.Url, new RequestOptions(), isAlone: false, Ct);
        var before = await PagesOfAsync(id);

        // Act
        await Task.WhenAll(Enumerable.Range(0, 8).Select(number => Task.Run(
            () => number % 2 == 0 ? visit.LeaveSiteAsync() : visit.DisposeAsync().AsTask(), Ct)));
        var after = await PagesOfAsync(id);

        // Assert
        after[0].Starts.Should().Be(0);
        before[0].Starts.Should().Be(1);
    }

    // The pages that run once another one wants to, which leaves again
    // The second instance's own slots also hold the pages of other tests' jobs, which its sweep sends again
    private PageRunner RunnerWith(PageSlots slots)
    {
        var services = Fixture.Other.Services;
        var visits = ActivatorUtilities.CreateInstance<Visits>(services, slots);
        var explorer = ActivatorUtilities.CreateInstance<CrawlExplorer>(services, visits);

        return ActivatorUtilities.CreateInstance<PageRunner>(services, visits, explorer);
    }

    private static async Task<int> CountWithAnotherAsync(PageSlots slots)
    {
        using var leaving = new CancellationTokenSource();
        var other = slots.EnterAsync(leaving.Token);
        var running = slots.Running;
        await leaving.CancelAsync();
        await Record.ExceptionAsync(async () => (await other).Dispose());

        return running;
    }

    private async Task<PageWork> WorkOfAsync(Guid id)
    {
        await using var session = NewSession();
        var job = await session.LoadAsync<Crawlstone.Engine.Jobs.Projections.Job>(id, Ct);
        var progress = await session.LoadAsync<JobProgress>(id, Ct);
        var pages = await PagesOfAsync(id);

        return new PageWork(job!, pages[0], progress!);
    }

    private static CrawlRequest WithSitemaps(SiteHost host) =>
        Crawl(host.Url("/").AbsoluteUri) with
        {
            Sitemap = SitemapMode.Include
        };
}
