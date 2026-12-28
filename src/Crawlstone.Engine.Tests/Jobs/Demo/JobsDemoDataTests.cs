using Crawlstone.Engine.Activity;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Infrastructure.DemoData;
using Crawlstone.Engine.Jobs.Demo;
using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Jobs.Projections;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.Runs;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Engine.Jobs.Webhooks;
using Crawlstone.Engine.Tests.Activity.Support;
using Marten;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Jobs.Demo;

public class JobsDemoDataTests(ActivityDemoFixture fixture) : TestBase(fixture), IClassFixture<ActivityDemoFixture>
{
    private JobsDemoData Demo =>
        Host.Services
            .GetServices<IDemoData>()
            .OfType<JobsDemoData>()
            .Single();

    [Fact]
    public async Task Given_A_Second_Run_Two_Jobs_Run()
    {
        // Arrange
        await Demo.SeedAsync(Ct);

        // Act
        await Demo.SeedAsync(Ct);
        var running = await Host.Services.GetRequiredService<IRunningJobs>().ListAsync(10, Ct);

        // Assert
        running.Select(job => job.Kind).Should().BeEquivalentTo([RequestKind.Crawl, RequestKind.Batch]);
        running.Select(job => (job.Done, job.Total)).Should().BeEquivalentTo([(74, 128), (31, 40)]);
    }

    [Fact]
    public async Task Has_A_Job_In_Every_State_Each_With_The_Pages_It_Counts()
    {
        // Act
        await Demo.SeedAsync(Ct);

        // Assert
        await using var session = NewSession();
        var jobs = await session.Query<Job>().ToListAsync(Ct);
        var pages = await session.Query<JobPage>().ToListAsync(Ct);
        var pagesOf = pages.ToLookup(page => page.JobId);

        jobs.Select(job => job.Status).Should().Contain(Enum.GetValues<JobStatus>());
        jobs.Should().Contain(job => job.ExpiresAt < Fixture.Clock.GetUtcNow());
        jobs.Should().Contain(job => job.Total == 3_000);

        jobs
            .Where(job => job.Status is JobStatus.Completed && pagesOf[job.Id].Any())
            .Should()
            .OnlyContain(job => pagesOf[job.Id].Count(page => page.State == JobPageState.Failed) == job.Failed);
    }

    [Fact]
    public async Task Has_A_Place_For_Each_Completed_Page_And_For_No_Other()
    {
        // Act
        await Demo.SeedAsync(Ct);

        // Assert
        await using var session = NewSession();
        var pages = await session.Query<JobPage>().ToListAsync(Ct);
        var (completed, others) = (pages.Where(IsCompleted), pages.Where(page => !IsCompleted(page)));

        others.Should().OnlyContain(page => page.Place == null);
        completed.GroupBy(page => page.JobId).Should().OnlyContain(job => HasNoGap(job));
    }

    private static bool IsCompleted(JobPage page) => page.State is JobPageState.Completed;

    private static bool HasNoGap(IEnumerable<JobPage> job) =>
        job
            .OrderBy(page => page.Ordinal)
            .Select((page, index) => page.Place == index + 1)
            .All(isNext => isNext);

    [Fact]
    public async Task Has_A_Job_With_Actions_That_Warns_Of_Its_Pages_On_Another_Site()
    {
        // Act
        await Demo.SeedAsync(Ct);

        // Assert
        await using var session = NewSession();
        var jobs = await session.Query<Job>().ToListAsync(Ct);
        var warned = jobs.Single(job => job.WithoutActions > 0);
        var pages = await session.Query<JobPage>().Where(page => page.JobId == warned.Id).ToListAsync(Ct);
        var request = Host.Services.GetRequiredService<JobRequests>().Open<CrawlRequest>(warned);

        pages.Count(page => page.Url.Host != warned.Host).Should().Be(warned.WithoutActions);
        request.Scrape.Browser.Actions.Should().NotBeEmpty();
        request.ExternalLinks.Should().BeTrue();
    }

    [Fact]
    public async Task Has_A_Webhook_Event_In_Every_State_And_Seals_The_Requests_Like_A_Start()
    {
        // Act
        await Demo.SeedAsync(Ct);

        // Assert
        await using var session = NewSession();
        var deliveries = await session.Query<WebhookDelivery>().ToListAsync(Ct);
        var told = await session.LoadAsync<Job>(deliveries[0].JobId, Ct);

        deliveries.Select(delivery => delivery.State).Should().Contain(Enum.GetValues<WebhookDeliveryState>());
        Host.Services.GetRequiredService<JobRequests>().WebhookOf(told!).Should().NotBeNull();
    }

    [Fact]
    public async Task Given_A_Sweep_The_Jobs_And_Their_Pages_Stay()
    {
        // Arrange
        await Demo.SeedAsync(Ct);
        await using var session = NewSession();
        var pages = await session.Query<JobPage>().CountAsync(Ct);

        // Act
        await Host.Services.GetRequiredService<JobSweep>().SweepAsync(Ct);

        // Assert
        var after = await session.Query<JobPage>().CountAsync(Ct);
        var running = await session.Query<Job>().CountAsync(job => job.Status == JobStatus.Running, Ct);

        after.Should().Be(pages);
        running.Should().Be(2);
    }
}
