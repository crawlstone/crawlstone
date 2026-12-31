using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Jobs;
using Crawlstone.Engine.Jobs.Events;
using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Scrape.Results;
using Crawlstone.Engine.Tests.Jobs.Support;
using Crawlstone.Engine.Tests.Testing.Assertions;

namespace Crawlstone.Engine.Tests.Jobs.Runs;

// A host whose own scraper stands before the Engine's, and has a say on the pages of jobs
public class HostRefusalTests(JobsFixture fixture) : JobsTestBase(fixture)
{
    private const string By = "Out of credits";

    private static readonly CrawlstoneError NotNow = new(ErrorCode.RateLimited, "Not now.");

    private static readonly CrawlstoneError NotPaid = new(ErrorCode.PaymentRequired, "Not paid for.");

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Given_A_Postponed_Page_It_Is_Tried_Again_And_The_Job_Is_Complete(bool hasActions)
    {
        // Arrange
        var postponed = 0;
        var site = NewSite();
        site.Answer = (request, _) =>
            request.Url.AbsolutePath is "/2" && Interlocked.Increment(ref postponed) <= 4
                ? throw new PagePostponedException(NotNow, TimeSpan.FromMilliseconds(1))
                : Task.FromResult(ScriptedSite.PageOf(request.Url));

        var request = Batch(site.Urls(3));
        if (hasActions) request = request with { Scrape = Clicking() };

        // Act
        var id = await StartAsync(request);
        var job = await WaitForEndAsync(id);
        var pages = await PagesOfAsync(id);

        // Assert
        job.Status.Should().Be(JobStatus.Completed);
        job.Completed.Should().Be(3);
        site.Visits.Should().HaveCount(7);
        pages.Should().OnlyContain(page => page.Attempts == 0 && page.Starts == 0 && page.Error == null);
    }

    [Fact]
    public async Task Given_A_Postponed_Page_A_Cancel_Ends_Its_Job()
    {
        // Arrange
        var asked = new TaskCompletionSource();
        var site = NewSite();
        site.Answer = (_, _) =>
        {
            asked.TrySetResult();
            throw new PagePostponedException(NotNow, TimeSpan.FromHours(1));
        };

        var id = await StartAsync(Batch(site.Url("/a")));
        await asked.Task.WaitAsync(Ct);

        // Act
        var job = await Canceller.CancelAsync(id, Member, Ct);
        var pages = await PagesOfAsync(id);

        // Assert
        job.Status.Should().Be(JobStatus.Cancelled);
        pages.Should().ContainSingle(page => page.State == JobPageState.Cancelled);
    }

    // Also when it is the last page, after which the job would be complete
    [Theory]
    [InlineData(4, 1)]
    [InlineData(2, 0)]
    public async Task Given_A_Refused_Job_Its_Page_Fails_And_It_Is_Cancelled(int count, int cancelled)
    {
        // Arrange
        var site = NewSite();
        site.Answer = AnswerUntil(site.Url(count is 2 ? "/2" : "/3"));
        var request = Batch(site.Urls(count)) with { Concurrency = 1 };

        // Act
        var id = await StartAsync(request);
        var job = await WaitForEndAsync(id);
        var pages = await PagesOfAsync(id);
        var events = await FetchStreamAsync(id);

        // Assert
        job.Status.Should().Be(JobStatus.Cancelled);
        job.Failed.Should().Be(1);
        pages.Count(page => page.State is JobPageState.Cancelled).Should().Be(cancelled);
        pages.Should().ContainSingle(page => page.ErrorCode == "payment_required");
        events.Select(e => e.Data).OfType<JobCancelled>().Should().ContainSingle(end => end.By == By);
        events.Select(e => e.Data).OfType<JobCompleted>().Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Refused_Job_The_Page_Under_Way_Is_Kept_And_No_Other_Starts()
    {
        // Arrange
        var held = new HeldPages(1);
        var site = NewSite();
        var answer = AnswerUntil(site.Url("/2"));
        site.Answer = (request, ct) =>
            request.Url.AbsolutePath is "/1"
                ? held.AnswerAsync(request, ct)
                : answer(request, ct);

        // Act
        var id = await StartAsync(Batch(site.Urls(5)) with { Concurrency = 2 });
        var refused = await WaitForAsync(id, job => job.Failed == 1);
        held.Open();
        var ended = await WaitForEndAsync(id);

        // Assert
        refused.Status.Should().Be(JobStatus.Running);
        ended.Status.Should().Be(JobStatus.Cancelled);
        ended.Completed.Should().Be(1);
        site.Visits.Should().HaveCount(2);
    }

    [Fact]
    public async Task Given_A_Refused_Batch_With_A_Page_Under_Way_It_Takes_No_More_Addresses()
    {
        // Arrange
        var held = new HeldPages(1);
        var site = NewSite();
        var answer = AnswerUntil(site.Url("/2"));
        site.Answer = (request, ct) =>
            request.Url.AbsolutePath is "/1"
                ? held.AnswerAsync(request, ct)
                : answer(request, ct);

        var appender = Service<BatchAppender>();
        var id = await StartAsync(Batch(site.Urls(2)));
        await WaitForAsync(id, job => job.Failed == 1);

        // Act
        Func<Task> append = () => appender.AppendAsync(id, [site.Url("/3")], ignoreInvalidUrls: false, Member, Ct);

        // Assert
        await append.Assert.FailsWithAsync(ErrorCode.InvalidRequest);
        held.Open();
        await WaitForEndAsync(id);
        site.Visits.Should().HaveCount(2);
    }

    [Fact]
    public async Task Given_A_Refusal_That_Looks_Like_A_Timeout_Its_Page_Fails_All_The_Same()
    {
        // Arrange
        var site = NewSite();
        site.Answer = (_, _) => throw new JobRefusedException(new CrawlstoneError(ErrorCode.Timeout, "Too late."), By);

        // Act
        var id = await StartAsync(Batch(site.Url("/a")));
        var job = await WaitForEndAsync(id);

        // Assert
        job.Status.Should().Be(JobStatus.Cancelled);
        job.Failed.Should().Be(1);
        site.Visits.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_A_Refused_Job_Its_Webhook_Still_Hears_Of_Its_Pages()
    {
        // Arrange
        var receiver = NewReceiver();
        var site = NewSite();
        site.Answer = AnswerUntil(site.Url("/2"));

        // Act
        await StartAsync(OneByOne(receiver.Webhook, site.Urls(3)));
        await receiver.WaitForAsync(3, Ct);

        // Assert
        receiver.Types.Should().Equal("job.started", "job.page", "job.page");
        receiver.Received.Should().ContainSingle(received => received.Body.Contains("payment_required"));
    }

    [Fact]
    public async Task Given_A_Crawl_Refused_At_Its_Start_It_Is_Cancelled_And_Not_Failed()
    {
        // Arrange
        var site = NewSite();
        site.Answer = AnswerUntil(site.Url("/"));

        // Act
        var id = await StartAsync(Crawl(site.Url("/")));
        var job = await WaitForEndAsync(id);
        var ends = await EndsOfAsync(id);

        // Assert
        job.Status.Should().Be(JobStatus.Cancelled);
        ends.Should().Equal(typeof(JobCancelled));
    }

    private static Func<ScrapeRequest, CancellationToken, Task<ScrapeResult>> AnswerUntil(
        string refused) =>
        (request, _) => request.Url == new Uri(refused)
            ? throw new JobRefusedException(NotPaid, By)
            : Task.FromResult(ScriptedSite.PageOf(request.Url));
}
