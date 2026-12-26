using Crawlstone.Engine.Jobs.Events;
using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Jobs.Runs;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Engine.Tests.Jobs.Support;

namespace Crawlstone.Engine.Tests.Jobs;

public class CancelJobTests(JobsFixture fixture) : JobsTestBase(fixture)
{
    [Fact]
    public async Task Given_Pages_Under_Way_Their_Fetches_Stop_And_No_Further_One_Starts()
    {
        // Arrange
        var held = new HeldPages(2);
        var site = NewSite();
        site.Answer = (request, ct) =>
            request.Url.AbsolutePath is "/1"
                ? Task.FromResult(ScriptedSite.PageOf(request.Url))
                : held.AnswerAsync(request, ct);

        var request = Batch(site.Urls(50)) with
        {
            Concurrency = 2
        };

        var id = await StartAsync(request);
        await held.Arrived.WaitAsync(Ct);

        // Act
        var job = await Canceller.CancelAsync(id, Member, Ct);
        await held.Left.WaitAsync(Ct);
        var pages = await PagesOfAsync(id);
        var ends = await EndsOfAsync(id);

        // Assert
        job.Total.Should().Be(50);
        job.Failed.Should().Be(0);
        job.Completed.Should().Be(1);
        job.Status.Should().Be(JobStatus.Cancelled);
        job.FinishedAt.Should().NotBeNull();
        ends.Should().Equal(typeof(JobCancelled));
        site.Visits.Should().HaveCount(3);
        pages[0].State.Should().Be(JobPageState.Completed);
        pages.Skip(1).Should().OnlyContain(page => page.State == JobPageState.Cancelled);
    }

    [Fact]
    public async Task Given_The_Last_Page_Ends_At_The_Same_Moment_The_Job_Has_One_End_And_Matching_Counts()
    {
        // Arrange
        var held = new HeldPages(1);
        var site = NewSite();
        site.Answer = held.AnswerAsync;
        var id = await StartAsync(Batch(site.Url("/a")));
        await held.Arrived.WaitAsync(Ct);
        var pages = await PagesOfAsync(id);
        var outcome = new PageOutcome(ScriptedSite.PageOf(pages[0].Url), Error: null, TimeSpan.Zero);

        // Act
        await Task.WhenAll(
            Finisher.FinishAsync(id, pages[0].Id, outcome, Ct),
            Canceller.CancelAsync(id, Member, Ct));

        var job = await Reader.GetAsync(id, Member, Ct);
        var ends = await EndsOfAsync(id);
        var after = await PagesOfAsync(id);

        // Assert
        ends.Should().ContainSingle();
        (job.Status, job.Completed, after[0].State).Should().BeOneOf(
            (JobStatus.Completed, 1, JobPageState.Completed),
            (JobStatus.Cancelled, 0, JobPageState.Cancelled));
    }

    [Fact]
    public async Task Given_A_Page_That_Ends_After_The_Cancel_It_Stays_Cancelled()
    {
        // Arrange
        var held = new HeldPages(1);
        var site = NewSite();
        site.Answer = held.AnswerAsync;
        var id = await StartAsync(Batch(site.Url("/a")));
        await held.Arrived.WaitAsync(Ct);
        var pages = await PagesOfAsync(id);
        var outcome = new PageOutcome(ScriptedSite.PageOf(pages[0].Url), Error: null, TimeSpan.Zero);
        await Canceller.CancelAsync(id, Member, Ct);

        // Act
        await Finisher.FinishAsync(id, pages[0].Id, outcome, Ct);
        var job = await Reader.GetAsync(id, Member, Ct);
        var after = await PagesOfAsync(id);

        // Assert
        job.Completed.Should().Be(0);
        job.Status.Should().Be(JobStatus.Cancelled);
        after[0].ResultBlob.Should().BeNull();
        after[0].State.Should().Be(JobPageState.Cancelled);
    }

    [Fact]
    public async Task Given_A_Job_That_Has_Ended_A_Cancel_Changes_Nothing()
    {
        // Arrange
        var id = await StartAsync(Batch(NewSite().Url("/a")));
        var before = await WaitForEndAsync(id);

        // Act
        var after = await Canceller.CancelAsync(id, Member, Ct);
        var ends = await EndsOfAsync(id);

        // Assert
        after.Should().Be(before);
        ends.Should().Equal(typeof(JobCompleted));
    }
}
