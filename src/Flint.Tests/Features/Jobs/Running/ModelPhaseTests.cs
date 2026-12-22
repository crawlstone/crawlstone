using Flint.Features.Jobs;
using Flint.Features.Jobs.Running;
using Flint.Features.Mapping;
using Flint.Features.Scraping;
using Flint.Tests.Features.Extraction.Support;
using Flint.Tests.Features.Jobs.Support;
using Flint.Tests.Features.Scraping.Support;
using Flint.Tests.Testing.Site;
using Microsoft.Extensions.Options;

namespace Flint.Tests.Features.Jobs.Running;

public class ModelPhaseTests(ModelFixture fixture)
    : ModelJobsTestBase(fixture), IClassFixture<ModelFixture>, IAsyncLifetime
{
    private const string PlacesSetting = "Llm:ConcurrentPages";

    private readonly TaskCompletionSource _gate = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly List<Guid> _hanging = [];

    public ValueTask InitializeAsync()
    {
        Model.AlwaysSays(Answer, _gate.Task);
        return ValueTask.CompletedTask;
    }

    [Fact]
    public async Task Given_A_Model_That_Hangs_On_More_Pages_Than_Workers_And_Places_Another_Job_Finishes()
    {
        // Arrange
        var sites = await HangOnMoreThanAllAsync();

        // Act
        var id = await StartAsync(Batch(NewSite(20), 20));
        var job = await WaitForEndAsync(id);

        // Assert
        job.Completed.Should().Be(20);
        Places.Held.Should().Be(PlacesOfJobs);
        sites.Sum(PagesFetchedOf).Should().Be(PlacesOfJobs + RoomOfJobs);
    }

    [Fact]
    public async Task Given_A_Model_That_Hangs_Its_Pages_Are_No_Suspects_Should_Flint_End()
    {
        // Act
        await HangOnMoreThanAllAsync();
        var pages = await Task.WhenAll(_hanging.Select(PagesOfAsync));

        // Assert
        Service<PageSlots>().Running.Should().Be(0);
        pages.SelectMany(page => page).Should().OnlyContain(page => page.Starts == 0);
    }

    [Fact]
    public async Task Given_Jobs_That_Hang_At_The_Model_A_Direct_Scrape_Gets_Its_Place()
    {
        // Arrange
        await HangOnMoreThanAllAsync();
        var request = Json.For(NewSite(1).Url("/1"));

        // Act
        var scrape = Service<IScraper>().ScrapeAsync(request, Member, Ct);
        await Model.WaitForCallsAsync(PlacesOfJobs + 1, Ct);
        var held = Places.Held;
        _gate.SetResult();
        var result = await scrape;

        // Assert
        held.Should().Be(PlacesOfJobs + 1);
        result.Json!.Value.GetRawText().Should().Be(Answer);
    }

    [Fact]
    public async Task Given_A_Page_At_The_Model_The_Next_One_Of_Its_Slow_Host_Goes_On()
    {
        // Arrange
        var site = NewSite(2).Robots("User-agent: *\nCrawl-delay: 1");
        await HangAsync(Batch(site, 1, Json));
        await Model.WaitForCallsAsync(1, Ct);

        // Act
        var id = await StartAsync(new BatchRequest { Urls = [site.Url("/2").AbsoluteUri] });
        var job = await WaitForEndAsync(id);

        // Assert
        job.Completed.Should().Be(1);
        Places.Held.Should().Be(1);
    }

    [Fact]
    public async Task Given_No_Room_For_More_Pages_Of_A_Slow_Host_Those_Without_A_Model_Still_Go_On()
    {
        // Arrange
        await ChangeAsync(PlacesSetting, 2);
        var held = new HeldPages(3);
        held.Open();
        var site = NewSite(5, held).Robots("User-agent: *\nCrawl-delay: 1");
        site.Answer("/plain", SiteAnswers.Html(Page));
        await HangAsync(Batch(site, 5, Json));
        await held.Arrived.WaitAsync(Ct);

        // Act
        var id = await StartAsync(new BatchRequest { Urls = [site.Url("/plain").AbsoluteUri] });
        var plain = await WaitForEndAsync(id);
        var fetched = PagesFetchedOf(site);
        _gate.SetResult();
        var hanging = await WaitForEndAsync(_hanging[0]);

        // Assert
        plain.Completed.Should().Be(1);
        fetched.Should().Be(3 + 1);
        hanging.Completed.Should().Be(5);
    }

    [Fact]
    public async Task Given_Pages_That_Wait_For_The_Model_A_Cancel_Ends_Them_And_Those_At_It()
    {
        // Arrange
        await HangOnMoreThanAllAsync();

        // Act
        await Task.WhenAll(_hanging.Select(CancelAsync));
        await WaitForNothingHeldAsync();
        var pages = await Task.WhenAll(_hanging.Select(PagesOfAsync));

        // Assert
        pages.SelectMany(page => page).Should().OnlyContain(page => page.State == JobPageState.Cancelled);
    }

    [Fact]
    public async Task Given_More_Places_In_The_Settings_Pages_That_Wait_Are_Read_At_Once()
    {
        // Arrange
        await HangOnMoreThanAllAsync();

        // Act
        await ChangeAsync(PlacesSetting, 40);
        await Model.WaitForCallsAsync(20, Ct);

        // Assert
        Places.HeldByJobs.Should().Be(20);
    }

    [Fact]
    public async Task Given_Pages_That_Waited_For_The_Model_Each_Ends_Once_With_Its_Answer()
    {
        // Arrange
        await HangOnMoreThanAllAsync();

        // Act
        _gate.SetResult();
        var jobs = await Task.WhenAll(_hanging.Select(WaitForEndAsync));
        await WaitForNothingHeldAsync();
        var pages = await Task.WhenAll(_hanging.Select(PagesOfAsync));

        // Assert
        Model.Calls.Should().HaveCount(40);
        jobs.Should().OnlyContain(job => job.Completed == 20);
        pages.SelectMany(page => page).Should().OnlyContain(page => page.Starts == 0 && page.Attempts == 0);
    }

    [Fact]
    public async Task Given_A_Crawl_With_Json_It_Still_Follows_Its_Links()
    {
        // Arrange
        _gate.SetResult();
        var site = Fixture.Site
            .NewHost()
            .Answer("/", SiteAnswers.Html(Page))
            .Answer("/next", SiteAnswers.Html(Page));

        var request = new CrawlRequest
        {
            Url = site.Url("/"),
            Sitemap = SitemapMode.Skip,
            Scrape = Json
        };

        // Act
        var started = await Service<JobStarter>().StartCrawlAsync(request, Member, key: null, Ct);
        var job = await WaitForEndAsync(Noted(started));

        // Assert
        job.Completed.Should().Be(2);
        Model.Calls.Should().HaveCount(2);
    }

    // Ends when as many pages wait as may, beside those the model reads
    private async Task<IReadOnlyList<SiteHost>> HangOnMoreThanAllAsync()
    {
        var held = new HeldPages(PlacesOfJobs + RoomOfJobs);
        held.Open();
        SiteHost[] sites = [NewSite(20, held), NewSite(20, held)];
        await Task.WhenAll(sites.Select(site => HangAsync(Batch(site, 20, Json))));
        await held.Arrived.WaitAsync(Timeouts.Tracked, TimeProvider.System, Ct);
        await Model.WaitForCallsAsync(PlacesOfJobs, Ct);
        await WaitForFreeWorkersAsync();

        return sites;
    }

    private async Task HangAsync(BatchRequest request)
    {
        var id = await StartAsync(request);

        lock (_hanging)
        {
            _hanging.Add(id);
        }
    }

    // Whoever gets all of them knows that no page has one
    private async Task WaitForFreeWorkersAsync()
    {
        var workers = Service<IOptionsMonitor<JobsOptions>>().CurrentValue.Workers;
        var slots = Enumerable
            .Range(0, workers)
            .Select(_ => Service<PageSlots>().EnterAsync(Ct))
            .ToList();
        var all = await Task.WhenAll(slots).WaitAsync(Timeouts.Tracked, TimeProvider.System, Ct);

        foreach (var slot in all)
        {
            slot.Dispose();
        }
    }

    private static int PagesFetchedOf(SiteHost site) => site.Paths.Count(path => path != "/robots.txt");

    public async ValueTask DisposeAsync()
    {
        await Task.WhenAll(_hanging.Select(CancelAsync));
        await ResetAsync(PlacesSetting);
        await WaitForNothingHeldAsync();
        GC.SuppressFinalize(this);
    }
}
