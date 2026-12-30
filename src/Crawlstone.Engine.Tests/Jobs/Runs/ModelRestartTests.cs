using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Jobs;
using Crawlstone.Engine.Jobs.Events;
using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.Results;
using Crawlstone.Engine.Map.Requests;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Scrape.Results;
using Crawlstone.Engine.Tests.Jobs.Support;
using Crawlstone.Engine.Tests.Scrape.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Marten;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Jobs.Runs;

// On a host of its own, which it stops
public sealed class ModelRestartTests(PostgresServer server) : IAsyncLifetime
{
    private const int Pages = 12;

    private readonly ModelFixture _fixture = new(server);

    private RestartedJobs _jobs = null!;

    public async ValueTask InitializeAsync()
    {
        await _fixture.InitializeAsync();
        _jobs = new RestartedJobs(_fixture);
    }

    [Fact]
    public async Task Given_Pages_At_The_Model_And_Before_It_A_Restart_Ends_Each_Of_Them_Once()
    {
        // Arrange
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var id = await _jobs.HangAsync(Pages, gate.Task);

        // Act
        await _jobs.StopAsync();
        gate.SetResult();
        await using var next = await _fixture.StartAgainAsync();
        var (job, pages, ends) = await _jobs.EndOfAsync(next, id);

        // Assert
        job.Completed.Should().Be(Pages);
        ends.Should().Equal(typeof(JobStarted), typeof(JobCompleted));
        pages.Should().HaveCount(Pages);
        pages.Should().OnlyContain(page => page.State == JobPageState.Completed && page.Starts == 0);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Given_A_Page_That_Acted_And_Waits_For_The_Model_A_Stop_Keeps_It_Without_Json(bool isCrawl)
    {
        // Arrange
        var (id, site) = await _jobs.WaitWithActionsAsync(isCrawl);

        // Act
        await _jobs.StopAsync();
        await using var next = await _fixture.StartAgainAsync();
        var (job, _, ends) = await _jobs.EndOfAsync(next, id);
        var content = await _jobs.ContentOfAsync(next, id);

        // Assert
        job.Completed.Should().Be(1);
        ends.Should().Equal(typeof(JobStarted), typeof(JobCompleted));
        content.Markdown.Should().NotBeNull();
        content.Warnings.Should().Contain(warning => warning.Contains("Crawlstone stopped"));
        site.Paths.Count(path => path == "/1").Should().Be(1);
    }

    public ValueTask DisposeAsync() => _fixture.DisposeAsync();

    // The helpers of the base, for a host that is started again
    private sealed class RestartedJobs(ModelFixture fixture) : ModelJobsTestBase(fixture)
    {
        public Task StopAsync() => Host.StopAsync(Ct);

        public async Task<Guid> HangAsync(int pages, Task gate)
        {
            var held = new HeldPages(pages);
            held.Open();
            Model.AlwaysSays(Answer, gate);
            var id = await StartAsync(Batch(NewSite(pages, held), pages, Json));
            await held.Arrived.WaitAsync(Timeouts.Tracked, TimeProvider.System, Ct);
            await Model.WaitForCallsAsync(PlacesOfJobs, Ct);

            return id;
        }

        // One page whose action has run, while others have every place at the model
        public async Task<(Guid Id, SiteHost Site)> WaitWithActionsAsync(bool isCrawl)
        {
            await Task.WhenAll(Enumerable.Range(0, PlacesOfJobs).Select(_ => Places.EnterForJobAsync(owner: null, Ct)));
            var held = new HeldPages(1);
            var site = NewSite(1, held);
            var scrape = Json with
            {
                Browser = new BrowserOptions { Actions = [new PressAction { Key = "Enter" }] }
            };

            var id = isCrawl
                ? await StartCrawlAsync(site, scrape)
                : await StartAsync(Batch(site, 1, scrape));
            held.Open();
            await held.Arrived.WaitAsync(Timeouts.Tracked, TimeProvider.System, Ct);
            await WaitForFreeWorkersAsync();

            return (id, site);
        }

        public async Task<ScrapeResult> ContentOfAsync(IAlbaHost host, Guid id)
        {
            var filter = new JobPageFilter(Include: JobPageExtra.Content);
            var pages = await host.Services
                .GetRequiredService<JobReader>()
                .ListPagesAsync(id, filter, Member, Ct);

            return pages.Items[0].Content!;
        }

        private async Task<Guid> StartCrawlAsync(SiteHost site, ScrapeOptions scrape)
        {
            var request = new CrawlRequest
            {
                Url = site.Url("/1"),
                Sitemap = SitemapMode.Skip,
                Scrape = scrape
            };
            var job = await Service<JobStarter>().StartCrawlAsync(request, Member, key: null, Ct);

            return Noted(job);
        }

        public async Task<(JobSummary Job, IReadOnlyList<JobPage> Pages, IReadOnlyList<Type> Ends)> EndOfAsync(
            IAlbaHost host, Guid id)
        {
            var job = await WaitForEndAsync(host, id);
            await using var session = host.Services
                .GetRequiredService<IDocumentStore>()
                .QuerySession();
            var pages = await session
                .Query<JobPage>()
                .Where(page => page.JobId == id)
                .ToListAsync(Ct);
            var events = await session.Events.FetchStreamAsync(id, token: Ct);

            return (job, pages, [.. events.Select(e => e.EventType)]);
        }
    }
}
