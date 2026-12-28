using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Jobs.Runs;
using Crawlstone.Engine.Scrape;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Scrape.Results;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Crawlstone.Engine.Tests.Jobs.Support;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Jobs.Runs;

public class PageAttemptTests(JobsFixture fixture) : JobsTestBase(fixture)
{
    private readonly FakeTimeProvider _time = new();

    private readonly CancellationTokenSource _stopping = new();

    [Fact]
    public async Task Given_A_Long_Wait_For_The_Model_Only_The_Time_At_It_Counts()
    {
        // Arrange
        var scraper = new SteppingScraper();
        var attempt = NewAttempt(scraper);

        // Act
        var running = attempt.RunAsync(Ct);
        await scraper.Left.WaitAsync(Ct);
        _time.Advance(TimeSpan.FromDays(1));
        var isEndedByWait = running.IsCompleted;
        scraper.Begin();
        await scraper.Begun.WaitAsync(Ct);
        _time.Advance(TimeSpan.FromDays(1));
        var ended = await Record.ExceptionAsync(() => running.WaitAsync(Timeouts.Tracked, TimeProvider.System, Ct));

        // Assert
        isEndedByWait.Should().BeFalse();
        ended.Assert.Refused(ErrorCode.Timeout);
    }

    [Fact]
    public async Task Given_A_Stop_During_The_Wait_The_Page_Comes_Back_Instead_Of_Failing()
    {
        // Arrange
        var scraper = new SteppingScraper();
        var attempt = NewAttempt(scraper);
        var running = attempt.RunAsync(Ct);
        await scraper.Left.WaitAsync(Ct);

        // Act
        await _stopping.CancelAsync();
        var ended = await Record.ExceptionAsync(() => running.WaitAsync(Timeouts.Tracked, TimeProvider.System, Ct));

        // Assert
        ended.Should().BeAssignableTo<OperationCanceledException>();
    }

    private PageAttempt NewAttempt(IScraper scraper)
    {
        var request = new ScrapeRequest
        {
            Url = new Uri(NewSite().Url("/a"))
        };

        return new PageAttempt(
            scraper: scraper,
            clock: new NetworkClock(_time),
            request: request,
            caller: new Caller(CallerKind.Job, null, "Job"),
            visit: new Visit(AggregateId, Service<PageStarts>()),
            stopping: _stopping.Token);
    }

    // Waits for the model until it is told, and then hangs there
    private sealed class SteppingScraper : IScraper
    {
        private readonly TaskCompletionSource _left = new(TaskCreationOptions.RunContinuationsAsynchronously);

        private readonly TaskCompletionSource _begin = new(TaskCreationOptions.RunContinuationsAsynchronously);

        private readonly TaskCompletionSource _begun = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task Left => _left.Task;

        public Task Begun => _begun.Task;

        public void Begin() => _begin.SetResult();

        public async Task<ScrapeResult> ScrapeAsync(
            ScrapeRequest request, Caller caller, ActionProgress progress, IScrapeSteps? steps,
            CancellationToken cancellationToken)
        {
            await steps!.LeaveSiteAsync();
            _left.SetResult();
            using var waiting = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, steps.Stopping);
            await _begin.Task.WaitAsync(waiting.Token);
            steps.BeginModel();
            _begun.SetResult();
            await new TaskCompletionSource().Task.WaitAsync(cancellationToken);

            throw new InvalidOperationException();
        }
    }
}
