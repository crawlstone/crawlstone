using Crawlstone.Engine.Infrastructure.Blobs;
using Crawlstone.Engine.Infrastructure.Critterstack.Persistence;
using Crawlstone.Engine.Jobs.Options;
using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Jobs.Projections;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.Runs;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Engine.Tests.Jobs.Support;
using Marten;
using Microsoft.Extensions.DependencyInjection;
using Wolverine;
using Wolverine.RDBMS;
using Wolverine.Util;

namespace Crawlstone.Engine.Tests.Jobs.Runs;

public class JobSweepTests(JobsFixture fixture) : JobsTestBase(fixture)
{
    [Fact]
    public async Task Given_A_Page_Whose_Message_Got_Lost_The_Job_Goes_On_To_Its_End()
    {
        // Arrange
        var site = NewSite();
        var id = await GivenStrandedJobAsync(site);

        // Act
        await Sweep.SweepAsync(Ct);
        var job = await WaitForEndAsync(id);

        // Assert
        job.Total.Should().Be(3);
        job.Completed.Should().Be(3);
        site.Paths.Should().BeEquivalentTo("/1", "/2", "/3");
    }

    [Fact]
    public async Task Given_Two_Sweeps_At_Once_Every_Page_Counts_Once()
    {
        // Arrange
        var id = await GivenStrandedJobAsync(NewSite());

        // Act
        await Task.WhenAll(Sweep.SweepAsync(Ct), Sweep.SweepAsync(Ct));
        var job = await WaitForEndAsync(id);
        var ends = await EndsOfAsync(id);

        // Assert
        job.Completed.Should().Be(3);
        ends.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_A_Job_Without_An_Open_Page_That_Never_Ended_It_Ends_Now()
    {
        // Arrange
        var id = await GivenStrandedJobAsync(NewSite());
        await using var session = NewSession();
        session.DeleteWhere<JobPage>(page => page.JobId == id);
        session.Store(new JobProgress { Id = id, LastProgressAt = Fixture.Clock.GetUtcNow() - JobSweep.Silence });
        await session.SaveChangesAsync(Ct);

        // Act
        await Sweep.SweepAsync(Ct);
        var job = await Reader.GetAsync(id, Member, Ct);

        // Assert
        job.Status.Should().Be(JobStatus.Completed);
    }

    [Fact]
    public async Task Given_A_Slow_Page_That_Is_Under_Way_It_Is_Left_Alone()
    {
        // Arrange
        var held = new HeldPages(1);
        var site = NewSite();
        site.Answer = held.AnswerAsync;
        var id = await StartAsync(Batch(site.Url("/a")));
        await held.Arrived.WaitAsync(Ct);
        await SilenceAsync(id);

        // Act
        await Sweep.SweepAsync(Ct);
        await using var session = NewSession();
        var progress = await session.LoadAsync<JobProgress>(id, Ct);

        held.Open();
        await WaitForEndAsync(id);

        // Assert
        site.Visits.Should().ContainSingle();
        progress!.LastProgressAt.Should().BeOnOrBefore(Fixture.Clock.GetUtcNow() - JobSweep.Silence);
    }

    [Fact]
    public async Task Given_A_Page_Whose_Message_Still_Waits_Behind_Others_The_Job_Is_Left_Alone()
    {
        // Arrange
        var site = NewSite();
        var id = await GivenStrandedJobAsync(site);
        var pages = await PagesOfAsync(id);
        await using var scope = Host.Services.CreateAsyncScope();
        var bus = scope.ServiceProvider.GetRequiredService<IMessageBus>();
        await bus.ScheduleAsync(new ScrapeJobPage(id, pages[0].Id), TimeSpan.FromHours(1));

        // Act
        await Sweep.SweepAsync(Ct);
        await using var session = NewSession();
        var progress = await session.LoadAsync<JobProgress>(id, Ct);

        // Assert
        site.Visits.Should().BeEmpty();
        progress!.LastProgressAt.Should().BeOnOrBefore(Fixture.Clock.GetUtcNow() - JobSweep.Silence);
    }

    [Fact]
    public async Task Given_A_Lost_Page_And_A_Message_About_Something_Else_The_Job_Goes_On()
    {
        // Arrange
        var id = await GivenStrandedJobAsync(NewSite());
        await GivenWaitingMessageAsync("job-delivery", id);

        // Act
        await Sweep.SweepAsync(Ct);
        var job = await WaitForEndAsync(id);

        // Assert
        job.Completed.Should().Be(3);
    }

    [Fact]
    public async Task Given_A_Page_That_Is_To_Be_Given_Up_Later_The_Job_Is_Left_Alone()
    {
        // Arrange
        var site = NewSite();
        var id = await GivenStrandedJobAsync(site);
        await GivenWaitingMessageAsync(typeof(AbandonJobPage).ToMessageTypeName(), id);

        // Act
        await Sweep.SweepAsync(Ct);
        var progress = await LoadAsync<JobProgress>(id);

        // Assert
        site.Visits.Should().BeEmpty();
        progress!.LastProgressAt.Should().Be(Fixture.Clock.GetUtcNow() - JobSweep.Silence);
    }

    [Fact]
    public async Task Given_An_Expired_Job_Its_Pages_And_Results_Go_And_The_Job_Stays()
    {
        // Arrange
        var id = await StartAsync(Batch(NewSite().Urls(3)));
        await WaitForEndAsync(id);
        var pages = await PagesOfAsync(id);

        // Act
        Fixture.Clock.Advance(TimeSpan.FromHours(new JobsOptions().RetentionHours));
        await Sweep.SweepAsync(Ct);
        var left = await PagesOfAsync(id);
        await using var blob = await Service<IBlobStore>().OpenAsync(pages[0].ResultBlob!, Ct);
        await using var session = NewSession();
        var progress = await session.LoadAsync<JobProgress>(id, Ct);
        var job = await Reader.GetAsync(id, Member, Ct);

        // Assert
        blob.Should().BeNull();
        left.Should().BeEmpty();
        job.Completed.Should().Be(3);
        progress!.PagesExpireAt.Should().BeNull();
    }

    [Fact]
    public async Task Given_A_Job_That_Has_Not_Expired_Its_Pages_Stay()
    {
        // Arrange
        var id = await StartAsync(Batch(NewSite().Urls(3)));
        await WaitForEndAsync(id);

        // Act
        await Sweep.SweepAsync(Ct);
        var pages = await PagesOfAsync(id);

        // Assert
        pages.Should().HaveCount(3);
    }

    [Fact]
    public async Task Given_An_Expired_Fingerprint_It_Goes()
    {
        // Arrange
        var key = new JobStartKey(Job.IdempotencyKey, TimeSpan.Zero);
        await Starter.StartBatchAsync(Batch(NewSite().Url("/a")), Member, key, Ct);
        var id = key.IdFor(Member, JobKind.Batch);

        // Act
        await Sweep.SweepAsync(Ct);
        await using var session = NewSession();
        var fingerprint = await session.LoadAsync<JobStartFingerprint>(id, Ct);

        // Assert
        fingerprint.Should().BeNull();
    }

    // As a killed instance leaves it: two pages were sent and nobody has their messages, one waits
    private async Task<Guid> GivenStrandedJobAsync(ScriptedSite site)
    {
        var request = Batch(site.Urls(3));
        await Given(Service<JobRequests>().Seal(request, BatchUrls.Of(request.Urls), keyId: null));
        await using var session = NewSession();

        JobPageState[] states = [JobPageState.Dispatched, JobPageState.Dispatched, JobPageState.Pending];

        foreach (var (index, state) in states.Index())
        {
            var url = new Uri(site.Url($"/{index + 1}"));

            session.Store(new JobPage
            {
                Id = Service<Ids>().New(),
                JobId = AggregateId,
                Ordinal = index + 1,
                Url = url,
                UrlKey = PageKey.Of(url),
                State = state
            });
        }

        session.Store(new JobProgress
        {
            Id = AggregateId,
            Discovered = 3,
            Dispatched = 2,
            Pending = 1,
            LastProgressAt = Fixture.Clock.GetUtcNow() - JobSweep.Silence
        });

        await session.SaveChangesAsync(Ct);
        return AggregateId;
    }

    // One that no instance takes up while the test runs
    private async Task GivenWaitingMessageAsync(string type, Guid jobId)
    {
        const string insert =
            $"""
            insert into {DatabaseConstants.IncomingTable}
                (id, status, owner_id, execution_time, attempts, body, message_type, received_at)
            values (?, 'Scheduled', 0, now() + interval '1 day', 0, convert_to(?, 'UTF8'), ?, 'local://durable/')
            """;

        await using var session = NewSession();
        session.QueueSqlCommand(insert, Service<Ids>().New(), $$"""{"jobId":"{{jobId}}"}""", type);
        await session.SaveChangesAsync(Ct);
    }

    private async Task SilenceAsync(Guid id)
    {
        await using var session = NewSession();
        var progress = await session.LoadAsync<JobProgress>(id, Ct);

        var silent = progress! with
        {
            LastProgressAt = Fixture.Clock.GetUtcNow() - JobSweep.Silence
        };

        session.Store(silent);
        await session.SaveChangesAsync(Ct);
    }
}
