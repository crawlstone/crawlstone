using System.Globalization;
using Flint.Features.Extraction.Places;
using Flint.Features.Fetching;
using Flint.Features.Jobs;
using Flint.Features.Jobs.Running;
using Flint.Features.Scraping;
using Flint.Features.Settings;
using Flint.Infrastructure.Callers;
using Flint.Infrastructure.Live;
using Flint.Tests.Features.Extraction.Support;
using Flint.Tests.Features.Scraping.Support;
using Flint.Tests.Testing.Site;
using Marten;
using Microsoft.Extensions.DependencyInjection;

namespace Flint.Tests.Features.Jobs.Support;

// Jobs on the real scraper, with a model that answers every page of a test as it says
public abstract class ModelJobsTestBase(ModelFixture fixture) : TestBase(fixture)
{
    protected const string Answer = """{"price":12}""";

    // Of the settings as they are at first: 8 workers, 16 places at the model
    protected const int PlacesOfJobs = 8;

    protected const int RoomOfJobs = 16;

    private ScrapingTestData Scraping => Data.Of<ScrapingTestData>();

    protected Caller Member => new(CallerKind.User, null, Data.Of<JobsTestData>().Member);

    protected string PageText => Scraping.Text;

    protected string Page => Scraping.Page;

    private protected ScriptedChatClient Model => ((ModelFixture)Fixture).ModelFor(Scraping.Text);

    protected ModelPlaces Places => Service<ModelPlaces>();

    protected ModelRoom Room => Service<ModelRoom>();

    protected static ScrapeOptions Json { get; } = new()
    {
        Formats = [new MarkdownFormat(), new JsonFormat { Prompt = "The price." }]
    };

    protected T Service<T>() where T : notnull => Host.Services.GetRequiredService<T>();

    // Every page of it has the text of the test
    protected SiteHost NewSite(int pages, HeldPages? held = null)
    {
        var site = Fixture.Site.NewHost();
        var answer = SiteAnswers.Html(Page);

        foreach (var number in Enumerable.Range(1, pages))
        {
            site.Answer($"/{number}", held is null ? answer : held.Held(answer));
        }

        return site;
    }

    protected static BatchRequest Batch(SiteHost site, int pages, ScrapeOptions? scrape = null) =>
        new()
        {
            Urls = [.. Enumerable.Range(1, pages).Select(number => site.Url($"/{number}").AbsoluteUri)],
            Concurrency = pages,
            Scrape = scrape ?? new ScrapeOptions()
        };

    protected async Task<Guid> StartAsync(BatchRequest request)
    {
        var job = await Service<JobStarter>().StartBatchAsync(request, Member, key: null, Ct);
        return job.Id;
    }

    protected Task CancelAsync(Guid id) => Service<JobCanceller>().CancelAsync(id, Member, Ct);

    protected Task<JobSummary> WaitForEndAsync(Guid id) => WaitForEndAsync(Host, id);

    protected async Task<JobSummary> WaitForEndAsync(IAlbaHost host, Guid id)
    {
        using var changed = new SemaphoreSlim(0);
        using var subscription = host.Services
            .GetRequiredService<ILiveFeed>()
            .Subscribe(LiveTopics.Job(id), _ =>
            {
                changed.Release();
                return Task.CompletedTask;
            });

        while (true)
        {
            var job = await host.Services
                .GetRequiredService<JobReader>()
                .GetAsync(id, Member, Ct);
            if (job.Status is not JobStatus.Running) return job;

            var isChanged = await changed.WaitAsync(Timeouts.Tracked, Ct);
            isChanged.Should().BeTrue("the job goes on, and it stands at {0}", job);
        }
    }

    protected async Task<IReadOnlyList<JobPage>> PagesOfAsync(Guid id)
    {
        await using var session = NewSession();

        return await session
            .Query<JobPage>()
            .Where(page => page.JobId == id)
            .OrderBy(page => page.Ordinal)
            .ToListAsync(Ct);
    }

    protected async Task ChangeAsync(string path, int value)
    {
        var settings = Service<RuntimeSettings>();
        var text = value.ToString(CultureInfo.InvariantCulture);
        await settings.ChangeAsync(path, text, settings.Get(path).Version, Member, Ct);
    }

    protected async Task ResetAsync(string path)
    {
        var settings = Service<RuntimeSettings>();
        await settings.ResetAsync(path, settings.Get(path).Version, Member, Ct);
    }

    // What a page holds goes back a moment after its end is saved
    protected async Task WaitForNothingHeldAsync()
    {
        var clock = Service<NetworkClock>();
        var start = clock.Now;
        const string nothing = "pages 0, workers 0, share 0, room 0, places 0, of jobs 0, callers 0";

        while (HeldNow() != nothing && clock.Since(start) < Timeouts.Tracked)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(10), clock.Provider, Ct);
        }

        HeldNow().Should().Be(nothing);
    }

    private string HeldNow() =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"pages {Service<RunningPages>().Jobs.Count}, workers {Service<PageSlots>().Running}, "
            + $"share {Service<SlowShare>().Held}, room {Room.Held}, places {Places.Held}, "
            + $"of jobs {Places.HeldByJobs}, callers {Places.CallersWaiting}");
}
