using Crawlstone.Engine.Features.Jobs;
using Crawlstone.Engine.Features.Jobs.Events;
using Crawlstone.Engine.Features.Jobs.Running;
using Crawlstone.Engine.Infrastructure.Persistence;
using Crawlstone.Engine.Tests.Features.Jobs.Support;

namespace Crawlstone.Engine.Tests.Features.Jobs.Running;

public class PageRedeliveryTests(JobsFixture fixture) : JobsTestBase(fixture)
{
    [Fact]
    public async Task Given_A_Page_That_Is_Done_Its_Message_Changes_Nothing()
    {
        // Arrange
        var site = NewSite();
        var id = await StartAsync(Batch(site.Urls(2)));
        var before = await WaitForEndAsync(id);
        var pages = await PagesOfAsync(id);

        // Act
        await InvokeMessageAndWaitAsync(new ScrapeJobPage(id, pages[0].Id));
        var after = await Reader.GetAsync(id, Member, Ct);

        // Assert
        after.Should().Be(before);
        site.Visits.Should().HaveCount(2);
    }

    [Fact]
    public async Task Given_A_Page_Under_Way_Its_Second_Message_Waits_For_The_First_And_Then_Goes_On()
    {
        // Arrange
        var running = new RunningPages();
        var message = new ScrapeJobPage(AggregateId, Service<Ids>().New());
        var first = await running.BeginAsync(message, Ct);

        // Act
        var beginning = running.BeginAsync(message, Ct);
        var isEarly = beginning.IsCompleted;
        first.Dispose();
        using var second = await beginning.WaitAsync(Ct);

        // Assert
        isEarly.Should().BeFalse();
        second.Should().NotBeSameAs(first);
        second.PageId.Should().Be(message.PageId);
    }

    [Fact]
    public async Task Given_A_Page_Under_Way_Its_Second_Message_Does_Not_Fetch_It_Again()
    {
        // Arrange
        var held = new HeldPages(1);
        var site = NewSite();
        site.Answer = held.AnswerAsync;
        var id = await StartAsync(Batch(site.Url("/a")));
        await held.Arrived.WaitAsync(Ct);
        var pages = await PagesOfAsync(id);

        // Act
        var repeated = Service<IPageRunner>().RunAsync(new ScrapeJobPage(id, pages[0].Id), Ct);
        held.Open();
        await repeated.WaitAsync(Ct);
        var job = await WaitForEndAsync(id);

        // Assert
        job.Total.Should().Be(1);
        job.Completed.Should().Be(1);
        site.Visits.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_Two_Instances_With_The_Same_Page_It_Counts_Once_And_The_Job_Ends_Once()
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
            Enumerable
                .Range(0, 8)
                .Select(_ => Finisher.FinishAsync(id, pages[0].Id, outcome, Ct)));

        held.Open();
        var job = await WaitForEndAsync(id);
        var ends = await EndsOfAsync(id);

        // Assert
        job.Total.Should().Be(1);
        job.Completed.Should().Be(1);
        ends.Should().Equal(typeof(JobCompleted));
    }

    [Fact]
    public async Task Given_All_Pages_End_At_The_Same_Moment_The_Job_Ends_Once()
    {
        // Arrange
        var held = new HeldPages(8);
        var site = NewSite();
        site.Answer = held.AnswerAsync;
        var request = Batch(site.Urls(8)) with
        {
            Concurrency = 8
        };

        // Act
        var id = await StartAsync(request);
        await held.Arrived.WaitAsync(Ct);
        held.Open();
        var job = await WaitForEndAsync(id);
        var ends = await EndsOfAsync(id);

        // Assert
        job.Completed.Should().Be(8);
        ends.Should().Equal(typeof(JobCompleted));
    }
}
