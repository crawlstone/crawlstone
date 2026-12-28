using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Jobs.Events;
using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Engine.Scrape;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Tests.Extraction.Support;
using Crawlstone.Engine.Tests.Jobs.Support;
using Crawlstone.Engine.Tests.Scrape.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Extensions.AI;

namespace Crawlstone.Engine.Tests.Jobs.Runs;

public class ModelStormTests(ModelFixture fixture) : ModelJobsTestBase(fixture), IClassFixture<ModelFixture>
{
    private const int Jobs = 24;

    private const int PagesPerJob = 10;

    private const int CallsBetween = 4;

    // The same course of chances on every run; only their order in time differs
    private readonly Random _random = new(20_261_222);

    private readonly Lock _drawing = new();

    [Fact]
    public async Task Given_Many_Jobs_With_Failures_Cancels_And_Other_Settings_Nothing_Stays_Held_And_No_Page_Is_Lost()
    {
        // Arrange
        Model.Always(AnswerSomehowAsync);
        var requests = Enumerable
            .Range(0, Jobs)
            .Select(NewRequest)
            .ToList();

        // Act
        var ids = await Task.WhenAll(requests.Select(StartAsync));
        var scrapes = Enumerable
            .Range(0, 30)
            .Select(_ => Task.Run(ScrapeSomehowAsync, Ct))
            .ToList();

        await DisturbAsync([.. ids.Where((_, number) => number % 4 == 0)]);
        await Task.WhenAll(scrapes);
        var jobs = await Task.WhenAll(ids.Select(WaitForEndAsync));
        await WaitForNothingHeldAsync();
        var pages = await Task.WhenAll(ids.Select(PagesOfAsync));
        var ends = await Task.WhenAll(ids.Select(EndsOfAsync));

        // Assert
        ends.Should().OnlyContain(count => count == 1);
        pages.Should().OnlyContain(ofJob => ofJob.Count == PagesPerJob);
        pages.SelectMany(page => page).Should().NotContain(page => IsSuspect(page));
        pages.SelectMany(page => page).Should().NotContain(page =>
            page.State == JobPageState.Pending || page.State == JobPageState.Dispatched);
        jobs
            .Where(job => job.Status is JobStatus.Completed)
            .Should()
            .OnlyContain(job => job.Completed + job.Failed == PagesPerJob);
    }

    // A cancelled page is never begun again, so what a cancel left of its count tells nothing
    private static bool IsSuspect(JobPage page) => page.State is not JobPageState.Cancelled && page.Starts != 0;

    // Every third without a model, every sixth at a slow host, and some pages that fail
    private BatchRequest NewRequest(int number)
    {
        var site = NewSite(PagesPerJob);
        if (number % 6 == 5) site.Robots("User-agent: *\nCrawl-delay: 1");
        site.Answer("/3", SiteAnswers.Status(500));
        site.Answer("/7", SiteAnswers.Reset());

        var scrape = number % 3 == 0 ? new ScrapeOptions() : Json;

        return Batch(site, PagesPerJob) with
        {
            Scrape = scrape with
            {
                Request = new RequestOptions { TimeoutMs = 5_000 }
            }
        };
    }

    private async Task<ChatResponse> AnswerSomehowAsync(CancellationToken cancellationToken)
    {
        switch (Draw(10))
        {
            case 0:
                await new TaskCompletionSource().Task.WaitAsync(cancellationToken);
                break;
            case 1:
                throw ProviderFailure.Of(401);
            case 2:
                return await ScriptedChatClient.ReplyOf("no json");
            case < 6:
                await LingerAsync(Draw(2_000), cancellationToken);
                break;
        }

        return await ScriptedChatClient.ReplyOf(Answer);
    }

    // A caller may leave at any moment, or be refused
    private async Task ScrapeSomehowAsync()
    {
        using var leaving = new CancellationTokenSource(TimeSpan.FromMilliseconds(Draw(3_000)), TimeProvider.System);

        try
        {
            await Service<IScraper>().ScrapeAsync(Json.For(NewSite(1).Url("/1")), Member, leaving.Token);
        }
        catch (Exception exception) when (exception is CrawlstoneException or OperationCanceledException)
        {
        }
    }

    // Other pages get in between, a few or many
    private static async Task LingerAsync(int turns, CancellationToken cancellationToken)
    {
        for (var turn = 0; turn < turns; turn++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await Task.Yield();
        }
    }

    // Changes the settings and cancels jobs in turn, each a few answers of the model after the one before
    private async Task DisturbAsync(IReadOnlyList<Guid> cancelled)
    {
        (int Places, int Workers)[] settings = [(2, 8), (24, 2), (1, 12), (16, 8)];
        var calls = 0;

        foreach (var (number, id) in cancelled.Index())
        {
            await Model.WaitForCallsAsync(calls += CallsBetween, Ct);
            await CancelAsync(id);
            if (number >= settings.Length) continue;

            await Model.WaitForCallsAsync(calls += CallsBetween, Ct);
            Reconfigure("Llm:ConcurrentPages", settings[number].Places);
            Reconfigure("Jobs:Workers", settings[number].Workers);
        }
    }

    private async Task<int> EndsOfAsync(Guid id)
    {
        var events = await FetchStreamAsync(id);

        return events.Count(e => e.EventType != typeof(JobStarted));
    }

    private int Draw(int count)
    {
        lock (_drawing)
        {
            return _random.Next(count);
        }
    }
}
