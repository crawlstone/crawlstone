using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Jobs.Events;
using Crawlstone.Engine.Jobs.Options;
using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Jobs.Projections;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Engine.Tests.Jobs.Support;
using Marten.Patching;

namespace Crawlstone.Engine.Tests.Jobs.Runs;

public class BatchRunTests(JobsFixture fixture) : JobsTestBase(fixture)
{
    [Fact]
    public async Task Given_500_Pages_Each_Is_Scraped_Once_And_The_Job_Ends_Once()
    {
        // Arrange
        var site = NewSite();
        var request = Batch(site.Urls(500)) with
        {
            Concurrency = 20
        };

        // Act
        var id = await StartAsync(request);
        var job = await WaitForEndAsync(id);
        var ends = await EndsOfAsync(id);

        // Assert
        job.Status.Should().Be(JobStatus.Completed);
        job.Total.Should().Be(500);
        job.Failed.Should().Be(0);
        job.Completed.Should().Be(500);
        ends.Should().Equal(typeof(JobCompleted));
        site.Paths.Should().OnlyHaveUniqueItems();
        site.Paths.Should().HaveCount(500);
        site.MostAtOnce.Should().BeLessThanOrEqualTo(20);
    }

    [Fact]
    public async Task Given_A_Concurrency_No_Further_Page_Starts_Before_One_Ends()
    {
        // Arrange
        var held = new HeldPages(2);
        var site = NewSite();
        site.Answer = held.AnswerAsync;
        var request = Batch(site.Urls(5)) with
        {
            Concurrency = 2
        };

        // Act
        var id = await StartAsync(request);
        await held.Arrived.WaitAsync(Ct);
        var pages = await PagesOfAsync(id);

        held.Open();
        var job = await WaitForEndAsync(id);

        // Assert
        pages.Select(page => page.State).Should().Equal(
            JobPageState.Dispatched,
            JobPageState.Dispatched,
            JobPageState.Pending,
            JobPageState.Pending,
            JobPageState.Pending);
        job.Completed.Should().Be(5);
        site.MostAtOnce.Should().Be(2);
    }

    [Fact]
    public async Task Given_A_Concurrency_Past_The_Setting_The_Setting_Counts()
    {
        // Arrange
        var held = new HeldPages(1);
        var site = NewSite();
        site.Answer = held.AnswerAsync;
        var request = Batch(site.Urls(30)) with
        {
            Concurrency = 1_000
        };

        // Act
        var id = await StartAsync(request);
        var pages = await PagesOfAsync(id);

        held.Open();
        await WaitForEndAsync(id);

        // Assert
        pages.Count(page => page.State is JobPageState.Dispatched).Should().Be(new JobsOptions().MaxConcurrency);
    }

    [Fact]
    public async Task Keeps_What_Became_Of_A_Page()
    {
        // Arrange
        var site = NewSite();

        // Act
        var id = await StartAsync(Batch(site.Url("/a")));
        await WaitForEndAsync(id);
        var pages = await PagesOfAsync(id);

        // Assert
        pages.Should().ContainSingle();
        pages[0].State.Should().Be(JobPageState.Completed);
        pages[0].Title.Should().Be("Preisliste");
        pages[0].StatusCode.Should().Be(200);
        pages[0].ResultBlob.Should().NotBeNull();
        pages[0].FetchedAt.Should().NotBeNull();
        pages[0].Error.Should().BeNull();
    }

    [Fact]
    public async Task Scrapes_In_The_Name_Of_Who_Started_The_Job()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var site = NewSite();

        // Act
        var job = await Starter.StartBatchAsync(Batch(site.Url("/a")), CallerOf(key), key: null, Ct);
        await WaitForEndAsync(job.Id);
        var pages = await PagesOfAsync(job.Id);

        // Assert
        site.Callers.Should().Equal(new Caller(CallerKind.Job, key.Id, key.Name, job.Id, pages[0].Id));
    }

    [Fact]
    public async Task Given_Two_Pages_Each_Names_Its_Job_And_Itself()
    {
        // Arrange
        var site = NewSite();

        // Act
        var id = await StartAsync(Batch(site.Urls(2)));
        await WaitForEndAsync(id);

        // Assert
        site.Callers.Should().HaveCount(2);
        site.Callers.Should().OnlyContain(caller => caller.JobId == id);
        site.Callers.Select(caller => caller.PageId).Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public async Task Given_A_Page_That_Runs_Again_It_Keeps_Its_Page_Id()
    {
        // Arrange
        var site = NewSite();
        site.Answer = (request, _) =>
            site.Visits.Count == 1
                ? throw new CrawlstoneException(new CrawlstoneError(ErrorCode.Timeout, "Not now."))
                : Task.FromResult(ScriptedSite.PageOf(request.Url));

        // Act
        var id = await StartAsync(Batch(site.Url("/a")));
        await WaitForEndAsync(id);
        var pages = await PagesOfAsync(id);

        // Assert
        site.Callers.Should().HaveCount(2);
        site.Callers.Should().OnlyContain(caller => caller.PageId == pages[0].Id);
    }

    [Fact]
    public async Task Given_A_Page_That_Fails_The_Job_Still_Completes()
    {
        // Arrange
        var site = NewSite();
        site.Answer = (request, _) =>
            request.Url.AbsolutePath is "/2"
                ? throw new CrawlstoneException(new CrawlstoneError(ErrorCode.DnsFailed, "No such host."))
                : Task.FromResult(ScriptedSite.PageOf(request.Url));

        // Act
        var id = await StartAsync(Batch(site.Urls(3)));
        var job = await WaitForEndAsync(id);
        var pages = await PagesOfAsync(id);

        // Assert
        job.Status.Should().Be(JobStatus.Completed);
        job.Total.Should().Be(3);
        job.Failed.Should().Be(1);
        job.Completed.Should().Be(2);
        pages[1].State.Should().Be(JobPageState.Failed);
        pages[1].Error.Should().Be("No such host.");
        pages[1].ErrorCode.Should().Be("dns_failed");
        pages[1].Attempts.Should().Be(1);
    }

    [Theory]
    [InlineData(ErrorCode.Timeout)]
    [InlineData(ErrorCode.ConnectionFailed)]
    public async Task Given_A_Site_Out_Of_Reach_The_Page_Is_Tried_Once_More_After_The_Others(ErrorCode code)
    {
        // Arrange
        var site = NewSite();
        site.Answer = (request, _) =>
            request.Url.AbsolutePath is "/1"
                ? throw new CrawlstoneException(new CrawlstoneError(code, "Not now."))
                : Task.FromResult(ScriptedSite.PageOf(request.Url));

        var request = Batch(site.Urls(3)) with
        {
            Concurrency = 1
        };

        // Act
        var id = await StartAsync(request);
        var job = await WaitForEndAsync(id);

        // Assert
        site.Paths.Should().Equal("/1", "/2", "/3", "/1");
        job.Failed.Should().Be(1);
        job.Completed.Should().Be(2);
    }

    [Fact]
    public async Task Given_A_Second_Try_That_Works_The_Page_Counts_As_Completed_Without_An_Error()
    {
        // Arrange
        var site = NewSite();
        site.Answer = (request, _) =>
            site.Visits.Count == 1
                ? throw new CrawlstoneException(new CrawlstoneError(ErrorCode.Timeout, "Not now."))
                : Task.FromResult(ScriptedSite.PageOf(request.Url));

        // Act
        var id = await StartAsync(Batch(site.Url("/a")));
        var job = await WaitForEndAsync(id);
        var pages = await PagesOfAsync(id);

        // Assert
        job.Total.Should().Be(1);
        job.Failed.Should().Be(0);
        job.Completed.Should().Be(1);
        pages[0].Error.Should().BeNull();
        pages[0].ErrorCode.Should().BeNull();
    }

    [Fact]
    public async Task Given_A_Title_Postgres_Refuses_The_Page_Is_Kept_Without_The_Null_Character()
    {
        // Arrange
        var site = NewSite();
        site.Answer = (request, _) => Task.FromResult(ScriptedSite.PageOf(request.Url, title: "Preis\0liste"));

        // Act
        var id = await StartAsync(Batch(site.Url("/a")));
        await WaitForEndAsync(id);
        var pages = await PagesOfAsync(id);

        // Assert
        pages[0].Title.Should().Be("Preisliste");
    }

    [Theory]
    [InlineData(typeof(InvalidOperationException))]
    [InlineData(typeof(TaskCanceledException))]
    public async Task Given_A_Scrape_That_Always_Breaks_The_Page_Fails_After_Three_Tries(Type exception)
    {
        // Arrange
        var site = NewSite();
        site.Answer = (_, _) => throw (Exception)Activator.CreateInstance(exception)!;

        // Act
        var id = await StartAsync(Batch(site.Url("/a")));
        var job = await WaitForEndAsync(id);
        var pages = await PagesOfAsync(id);

        // Assert
        job.Failed.Should().Be(1);
        job.Status.Should().Be(JobStatus.Completed);
        pages[0].ErrorCode.Should().Be("internal");
        site.Visits.Should().HaveCount(3);
    }

    [Fact]
    public async Task Given_Two_Jobs_The_Smaller_One_Does_Not_Wait_For_The_Larger_One()
    {
        // Arrange
        var held = new HeldPages(1);
        var (large, small) = (NewSite(), NewSite());
        large.Answer = held.AnswerAsync;

        // Act
        var largeId = await StartAsync(Batch(large.Urls(100)));
        var smallId = await StartAsync(Batch(small.Urls(10)));
        var smallJob = await WaitForEndAsync(smallId);
        var largeJob = await Reader.GetAsync(largeId, Member, Ct);

        held.Open();
        await WaitForEndAsync(largeId);

        // Assert
        smallJob.Completed.Should().Be(10);
        largeJob.Completed.Should().Be(0);
    }

    [Fact]
    public async Task Given_A_Request_Whose_Key_Is_Lost_Every_Page_Fails_And_The_Job_Ends()
    {
        // Arrange
        var held = new HeldPages(1);
        var site = NewSite();
        site.Answer = held.AnswerAsync;
        var request = Batch(site.Urls(3)) with
        {
            Concurrency = 1
        };

        var id = await StartAsync(request);
        await held.Arrived.WaitAsync(Ct);
        await using var session = NewSession();
        session.Patch<Job>(id).Set(job => job.ProtectedRequest, "lost");
        await session.SaveChangesAsync(Ct);

        // Act
        held.Open();
        var ended = await WaitForEndAsync(id);
        var pages = await PagesOfAsync(id);

        // Assert
        ended.Failed.Should().Be(2);
        ended.Completed.Should().Be(1);
        pages[2].ErrorCode.Should().Be("internal");
        site.Visits.Should().ContainSingle();
    }
}
