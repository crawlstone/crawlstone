using Flint.Features.Fetching;
using Flint.Features.Jobs;
using Flint.Features.Jobs.Events;
using Flint.Features.Scraping;
using Flint.Infrastructure.Errors;
using Flint.Tests.Features.Extraction.Support;
using Flint.Tests.Features.Jobs.Support;
using Flint.Tests.Features.Scraping.Support;
using Flint.Tests.Testing.Site;
using Microsoft.Extensions.AI;

namespace Flint.Tests.Features.Jobs.Running;

public class ModelStormTests(ModelFixture fixture) : ModelJobsTestBase(fixture), IClassFixture<ModelFixture>
{
    private const int Jobs = 24;

    private const int PagesPerJob = 10;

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

        var changes = ChangeSettingsAsync();
        await Task.WhenAll(ids.Where((_, number) => number % 4 == 0).Select(CancelLaterAsync));
        await changes;
        await Task.WhenAll(scrapes);
        var jobs = await Task.WhenAll(ids.Select(WaitForEndAsync));
        await WaitForNothingHeldAsync();
        var pages = await Task.WhenAll(ids.Select(PagesOfAsync));
        var ends = await Task.WhenAll(ids.Select(EndsOfAsync));

        // Assert
        ends.Should().OnlyContain(count => count == 1);
        pages.Should().OnlyContain(ofJob => ofJob.Count == PagesPerJob);
        pages.SelectMany(page => page).Should().OnlyContain(page => page.Starts == 0);
        pages.SelectMany(page => page).Should().NotContain(page =>
            page.State == JobPageState.Pending || page.State == JobPageState.Dispatched);
        jobs
            .Where(job => job.Status is JobStatus.Completed)
            .Should()
            .OnlyContain(job => job.Completed + job.Failed == PagesPerJob);
    }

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
                await Task.Delay(TimeSpan.FromMilliseconds(Draw(200)), TimeProvider.System, cancellationToken);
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
        catch (Exception exception) when (exception is FlintException or OperationCanceledException)
        {
        }
    }

    private async Task CancelLaterAsync(Guid id)
    {
        await Task.Delay(TimeSpan.FromMilliseconds(Draw(2_000)), TimeProvider.System, Ct);
        await CancelAsync(id);
    }

    private async Task ChangeSettingsAsync()
    {
        foreach (var (places, workers) in new[] { (2, 8), (24, 2), (1, 12), (16, 8) })
        {
            await ChangeAsync("Llm:ConcurrentPages", places);
            await ChangeAsync("Jobs:Workers", workers);
            await Task.Delay(TimeSpan.FromMilliseconds(400), TimeProvider.System, Ct);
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
