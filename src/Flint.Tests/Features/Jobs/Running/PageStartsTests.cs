using Flint.Features.Jobs;
using Flint.Features.Jobs.Running;
using Flint.Tests.Features.Jobs.Support;
using Marten.Patching;
using Microsoft.Extensions.DependencyInjection;

namespace Flint.Tests.Features.Jobs.Running;

public class PageStartsTests(JobsFixture fixture) : JobsTestBase(fixture)
{
    [Fact]
    public async Task Given_A_Page_That_Ended_Flint_Each_Time_It_Fails_And_The_Job_Ends()
    {
        // Arrange
        var held = new HeldPages(1);
        var site = NewSite();
        site.Answer = held.AnswerAsync;
        var request = Batch(site.Urls(2)) with
        {
            Concurrency = 1
        };

        var id = await StartAsync(request);
        await held.Arrived.WaitAsync(Ct);
        var waiting = (await PagesOfAsync(id))[1];
        await GivenStartsAsync(waiting.Id, PageStarts.Most);

        // Act
        held.Open();
        var job = await WaitForEndAsync(id);
        var pages = await PagesOfAsync(id);

        // Assert
        job.Failed.Should().Be(1);
        job.Status.Should().Be(JobStatus.Completed);
        site.Paths.Should().Equal("/1");
        pages[1].ErrorCode.Should().Be("internal");
        pages[1].Error.Should().Be("Flint ended 3 times while it worked on this page.");
    }

    [Fact]
    public async Task Given_A_Page_Under_Way_Its_Start_Counts_Until_It_Ends()
    {
        // Arrange
        var held = new HeldPages(1);
        var site = NewSite();
        site.Answer = held.AnswerAsync;

        // Act
        var id = await StartAsync(Batch(site.Url("/a")));
        await held.Arrived.WaitAsync(Ct);
        var underWay = await PagesOfAsync(id);
        held.Open();
        await WaitForEndAsync(id);
        var ended = await PagesOfAsync(id);

        // Assert
        ended[0].Starts.Should().Be(0);
        underWay[0].Starts.Should().Be(1);
    }

    [Fact]
    public async Task Given_A_Host_That_Stops_In_Order_The_Start_Of_Its_Page_Does_Not_Count()
    {
        // Arrange
        var held = new HeldPages(2);
        var site = NewSite();
        site.Answer = held.AnswerAsync;
        var id = await StartAsync(Batch(site.Url("/a")));
        var pages = await PagesOfAsync(id);
        using var stopping = new CancellationTokenSource();
        var other = Fixture.Other.Services.GetRequiredService<IPageRunner>();

        // Act
        var running = other.RunAsync(new ScrapeJobPage(id, pages[0].Id), stopping.Token);
        await held.Arrived.WaitAsync(Ct);
        await stopping.CancelAsync();
        var stop = await Record.ExceptionAsync(() => running);
        var stopped = await PagesOfAsync(id);
        held.Open();
        await WaitForEndAsync(id);

        // Assert
        stop.Should().BeAssignableTo<OperationCanceledException>();
        stopped[0].Starts.Should().Be(1);
    }

    [Fact]
    public async Task Given_A_Page_That_Was_Under_Way_When_Flint_Ended_It_Runs_Without_Others_Beside_It()
    {
        // Arrange
        var isAlone = false;
        var isOtherDone = false;
        var held = new HeldPages(1);
        var site = NewSite();
        site.Answer = (request, ct) =>
        {
            isAlone = Volatile.Read(ref isOtherDone);
            return held.AnswerAsync(request, ct);
        };

        var id = await StartAsync(Batch(site.Urls(2)) with { Concurrency = 1 });
        await held.Arrived.WaitAsync(Ct);
        var waiting = (await PagesOfAsync(id))[1];
        await GivenStartsAsync(waiting.Id, 1);
        var other = await Service<PageSlots>().EnterAsync(Ct);

        // Act
        held.Open();
        await WaitForAsync(id, job => job.Completed == 1);
        await GivenAJobOnTheOtherInstanceAsync();
        Volatile.Write(ref isOtherDone, true);
        other.Dispose();
        var job = await WaitForEndAsync(id);

        // Assert
        job.Completed.Should().Be(2);
        isAlone.Should().BeTrue();
    }

    // It takes longer than a page that doesn't wait for anything
    private async Task GivenAJobOnTheOtherInstanceAsync()
    {
        var starter = Fixture.Other.Services.GetRequiredService<JobStarter>();
        var job = await starter.StartBatchAsync(Batch(NewSite().Urls(20)), Member, key: null, Ct);
        await WaitForEndAsync(job.Id);
    }

    private async Task GivenStartsAsync(Guid pageId, int starts)
    {
        await using var session = NewSession();
        session.Patch<JobPage>(pageId).Set(page => page.Starts, starts);
        await session.SaveChangesAsync(Ct);
    }
}
