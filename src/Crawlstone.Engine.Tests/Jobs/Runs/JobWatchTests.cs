using Crawlstone.Engine.Jobs;
using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Jobs.Runs;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Engine.Tests.Jobs.Support;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Jobs.Runs;

public class JobWatchTests(JobsFixture fixture) : JobsTestBase(fixture)
{
    [Fact]
    public async Task Given_A_Cancel_On_Another_Instance_The_Fetches_Here_Stop()
    {
        // Arrange
        var held = new HeldPages(2);
        var site = NewSite();
        site.Answer = held.AnswerAsync;
        var id = await StartAsync(Batch(site.Urls(2)));
        await held.Arrived.WaitAsync(Ct);
        var other = Fixture.Other.Services.GetRequiredService<JobCanceller>();

        // Act
        var job = await other.CancelAsync(id, Member, Ct);
        Fixture.Clock.Advance(JobWatch.Interval);
        await held.Left.WaitAsync(Ct);
        var pages = await PagesOfAsync(id);

        // Assert
        job.Status.Should().Be(JobStatus.Cancelled);
        pages.Should().OnlyContain(page => page.State == JobPageState.Cancelled);
    }
}
