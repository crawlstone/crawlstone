using Crawlstone.Engine.ApiKeys;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Jobs;
using Crawlstone.Engine.Jobs.Projections;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Engine.Jobs.Views;
using Crawlstone.Engine.Tests.Jobs.Views.Support;
using Marten;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Jobs.Views;

public class JobListTests(JobListFixture fixture) : TestBase(fixture), IClassFixture<JobListFixture>
{
    // A key of the test's own, so the jobs of other tests stay out of its pages
    private readonly Guid _key = Guid.CreateVersion7(fixture.Clock.GetUtcNow());

    // Ids a millisecond apart, so their order is that of the calls
    private int _made;

    private IJobList List => Host.Services.GetRequiredService<IJobList>();

    private JobRowFilter Own => new(KeyId: _key);

    private Job NewJob(JobStatus status = JobStatus.Completed, JobKind kind = JobKind.Crawl) =>
        new()
        {
            Id = Guid.CreateVersion7(Fixture.Clock.GetUtcNow().AddMilliseconds(++_made)),
            Kind = kind,
            Status = status,
            Url = kind is JobKind.Crawl ? new Uri("https://docs.example/") : null,
            Host = "docs.example",
            Request = System.Text.Json.JsonSerializer.SerializeToElement(new { }),
            ProtectedRequest = "",
            KeyId = _key,
            StartedBy = "Price monitor",
            StartedAt = Fixture.Clock.GetUtcNow(),
            Total = 10,
            Completed = 7,
            Failed = 2
        };

    private async Task<IReadOnlyList<Job>> StoreAsync(params Job[] jobs)
    {
        await using var session = NewSession();
        session.Store(jobs);
        await session.SaveChangesAsync(Ct);
        return jobs;
    }

    private JobProgress ProgressOf(Job job) =>
        new()
        {
            Id = job.Id,
            Status = JobStatus.Running,
            Discovered = 21,
            Skipped = 1,
            Completed = 4,
            Failed = 1,
            Pending = 15,
            LastProgressAt = Fixture.Clock.GetUtcNow().AddDays(1)
        };

    [Fact]
    public async Task Pages_Through_The_Jobs_From_The_Newest_Without_A_Gap_Or_Repeat()
    {
        // Arrange
        var jobs = await StoreAsync(NewJob(), NewJob(), NewJob(), NewJob(), NewJob());

        // Act
        var first = await List.ListAsync(Own, null, 3, Ct);
        var second = await List.ListAsync(Own, first.NextCursor, 3, Ct);

        // Assert
        List<Guid> read = [.. first.Rows.Concat(second.Rows).Select(row => row.Id)];
        read.Should().Equal(jobs.Select(job => job.Id).OrderDescending());
        second.NextCursor.Should().BeNull();
        first.Total.Should().Be(5);
    }

    [Theory]
    [InlineData(JobStatus.Completed)]
    [InlineData(JobStatus.Running)]
    public async Task Given_Pages_Read_Without_Their_Actions_The_Row_Has_The_Warning(JobStatus status)
    {
        // Arrange
        var isRunning = status is JobStatus.Running;
        var jobs = await StoreAsync(NewJob(status) with { WithoutActions = isRunning ? 0 : 2 }, NewJob());
        await using (var session = NewSession())
        {
            session.Store(ProgressOf(jobs[0]) with { WithoutActions = isRunning ? 2 : 0 });
            await session.SaveChangesAsync(Ct);
        }

        // Act
        var found = await List.ListAsync(Own, null, 10, Ct);

        // Assert
        found.Rows.Single(row => row.Id == jobs[0].Id).Warning.Should().StartWith("2 pages were read without");
        found.Rows.Single(row => row.Id == jobs[1].Id).Warning.Should().BeNull();
    }

    [Fact]
    public async Task Given_A_Status_Only_Those_Jobs_Show()
    {
        // Arrange
        var jobs = await StoreAsync(NewJob(), NewJob(JobStatus.Failed), NewJob(JobStatus.Cancelled));

        // Act
        var found = await List.ListAsync(Own with { Status = JobStatus.Failed }, null, 10, Ct);

        // Assert
        found.Rows.Select(row => row.Id).Should().Equal(jobs[1].Id);
    }

    [Fact]
    public async Task Given_A_Type_Only_Those_Jobs_Show()
    {
        // Arrange
        var jobs = await StoreAsync(NewJob(), NewJob(kind: JobKind.Batch));

        // Act
        var found = await List.ListAsync(Own with { Kind = JobKind.Batch }, null, 10, Ct);

        // Assert
        found.Rows.Select(row => row.Id).Should().Equal(jobs[1].Id);
    }

    [Fact]
    public async Task Given_A_Key_Only_Its_Jobs_Show()
    {
        // Arrange
        var jobs = await StoreAsync(NewJob(), NewJob() with { KeyId = Guid.CreateVersion7(Fixture.Clock.GetUtcNow()) });

        // Act
        var found = await List.ListAsync(Own, null, 10, Ct);

        // Assert
        found.Rows.Select(row => row.Id).Should().Equal(jobs[0].Id);
    }

    [Fact]
    public async Task Given_Two_Of_Three_Keys_Only_Their_Jobs_Show_Over_Pages()
    {
        // Arrange
        var second = Guid.CreateVersion7(Fixture.Clock.GetUtcNow());
        var jobs = await StoreAsync(
            NewJob(),
            NewJob() with { KeyId = second },
            NewJob() with { KeyId = Guid.CreateVersion7(Fixture.Clock.GetUtcNow()) },
            NewJob() with { KeyId = null },
            NewJob());
        var filter = new JobRowFilter(KeyIds: [_key, second]);

        // Act
        var first = await List.ListAsync(filter, null, 2, Ct);
        var next = await List.ListAsync(filter, first.NextCursor, 2, Ct);
        var unshown = await List.CountUnshownAsync(filter, new ShownJobs(null, []), 10, Ct);

        // Assert
        List<Guid> read = [.. first.Rows.Concat(next.Rows).Select(row => row.Id)];
        read.Should().Equal(jobs[4].Id, jobs[1].Id, jobs[0].Id);
        next.NextCursor.Should().BeNull();
        first.Total.Should().Be(3);
        unshown.Should().Be(3);
    }

    [Fact]
    public async Task Given_An_Empty_Set_Of_Keys_No_Job_Shows()
    {
        // Arrange
        await StoreAsync(NewJob(), NewJob() with { KeyId = null });
        var filter = new JobRowFilter(KeyIds: []);

        // Act
        var found = await List.ListAsync(filter, null, 10, Ct);
        var unshown = await List.CountUnshownAsync(filter, new ShownJobs(null, []), 10, Ct);

        // Assert
        found.Rows.Should().BeEmpty();
        found.Total.Should().Be(0);
        unshown.Should().Be(0);
    }

    [Fact]
    public async Task Given_A_Key_Outside_The_Set_Of_Keys_No_Job_Shows()
    {
        // Arrange
        await StoreAsync(NewJob());
        var filter = Own with { KeyIds = [Guid.CreateVersion7(Fixture.Clock.GetUtcNow())] };

        // Act
        var found = await List.ListAsync(filter, null, 10, Ct);

        // Assert
        found.Rows.Should().BeEmpty();
    }

    [Fact]
    public void A_Set_Of_Keys_Does_Not_Narrow_The_List()
    {
        // Act
        var filter = new JobRowFilter(KeyIds: []);

        // Assert
        filter.IsNarrowed.Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Running_Job_Its_Counts_Come_From_Its_Progress()
    {
        // Arrange
        var jobs = await StoreAsync(NewJob(JobStatus.Running), NewJob());
        await using var session = NewSession();
        session.Store(ProgressOf(jobs[0]), ProgressOf(jobs[1]));
        await session.SaveChangesAsync(Ct);

        // Act
        var found = await List.ReadAsync([jobs[0].Id, jobs[1].Id], Ct);

        // Assert
        found.Select(row => (row.Total, row.Done, row.Failed)).Should().Equal((20, 5, 1), (10, 9, 2));
    }

    [Fact]
    public async Task Given_Ids_Their_Rows_Come_In_That_Order_Without_The_Missing_Ones()
    {
        // Arrange
        var jobs = await StoreAsync(NewJob(), NewJob());

        // Act
        var found = await List.ReadAsync([jobs[1].Id, Guid.CreateVersion7(Fixture.Clock.GetUtcNow()), jobs[0].Id], Ct);

        // Assert
        found.Select(row => row.Id).Should().Equal(jobs[1].Id, jobs[0].Id);
        found[0].StartedBy.Should().Be("Price monitor");
    }

    [Fact]
    public async Task Counts_The_Jobs_That_Are_Not_Shown_Up_To_The_Most_Asked_For()
    {
        // Arrange
        var jobs = await StoreAsync(NewJob(), NewJob(), NewJob(), NewJob(), NewJob());
        var shown = new ShownJobs(null, [jobs[0].Id]);

        // Act
        var all = await List.CountUnshownAsync(Own, shown, 100, Ct);
        var capped = await List.CountUnshownAsync(Own, shown, 2, Ct);

        // Assert
        all.Should().Be(4);
        capped.Should().Be(2);
    }

    [Fact]
    public async Task Given_Older_Jobs_Below_The_Page_They_Are_Not_News()
    {
        // Arrange
        var jobs = await StoreAsync(NewJob(), NewJob(), NewJob(), NewJob());
        var shown = new ShownJobs(jobs[1].Id, [jobs[2].Id, jobs[1].Id]);

        // Act
        var unshown = await List.CountUnshownAsync(Own, shown, 100, Ct);

        // Assert
        unshown.Should().Be(1);
    }

    [Fact]
    public async Task Lists_The_Keys_By_Name()
    {
        // Arrange
        var administration = Host.Services.GetRequiredService<ApiKeyAdministration>();
        var member = new Caller(CallerKind.User, null, "Anna Gruber");
        var second = await administration.IssueAsync(new IssueApiKey("Zeta"), member, Ct);
        var first = await administration.IssueAsync(new IssueApiKey("alpha"), member, Ct);

        // Act
        var keys = await List.ListKeysAsync(Ct);

        // Assert
        keys.Select(key => key.Id).Should().ContainInOrder(first.Id, second.Id);
    }
}
