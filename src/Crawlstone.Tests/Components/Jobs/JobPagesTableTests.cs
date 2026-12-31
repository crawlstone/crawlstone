using Crawlstone.Dashboard.Components.Jobs;
using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Infrastructure.LiveData;
using Crawlstone.Engine.Jobs;
using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Tests.Components.Jobs.Support;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Tests.Components.Jobs;

public class JobPagesTableTests : ComponentTestBase
{
    private static readonly Guid JobId = new("0194e000-0000-7000-8000-000000000001");

    private static readonly JobPageRow Waiting =
        new(
            new Guid("0194e000-0000-7000-8000-000000000021"), 1, new Uri("https://docs.example/guides/a"),
            JobPageState.Pending, null, null, null, null, null);

    private readonly StubJobDetail _jobs = new();

    private readonly LiveFeed _feed = new(NullLogger<LiveFeed>.Instance);

    private readonly FakeTimeProvider _clock = new(JobRows.Moment.AddMinutes(5));

    public JobPagesTableTests()
    {
        Services.AddSingleton<IJobDetail>(_jobs);
        Services.AddSingleton<ILiveFeed>(_feed);
        Services.AddSingleton<TimeProvider>(_clock);
    }

    [Theory]
    [InlineData(null, 2, "")]
    [InlineData(JobPageState.Pending, 1, "Show 1 new page")]
    public async Task Given_A_Page_Found_Since_It_Joins_By_Itself_Unless_A_State_Is_Chosen(
        JobPageState? state, int rows, string offered)
    {
        // Arrange
        _jobs.Pages.Add(Waiting);
        var cut = Render<JobPagesTable>(parameters => parameters
            .Add(table => table.Detail, _jobs)
            .Add(table => table.JobId, JobId)
            .Add(table => table.State, state)
            .Add(table => table.IsRunning, true)
            .Add(table => table.Host, "docs.example"));

        cut.WaitForElement(".job-page-open");
        _jobs.Pages.Add(Waiting with
        {
            Id = new Guid("0194e000-0000-7000-8000-000000000022"),
            Ordinal = 2,
            Url = new Uri("https://docs.example/guides/b")
        });
        _jobs.Newer = 1;

        // Act
        await cut.InvokeAsync(() =>
        {
            _feed.Publish(new LiveUpdate(LiveTopics.Job(JobId), JobId));
            _clock.Advance(TimeSpan.FromMilliseconds(500));
        });

        // Assert
        cut.WaitForAssertion(
            () => cut.FindAll(".job-page-open").Count.Should().Be(rows), Timeouts.Render);
        cut.WaitForAssertion(
            () => string.Concat(cut.FindAll(".job-section-actions [role=status] button")
                    .Select(button => button.TextContent.Trim()))
                .Should().Be(offered),
            Timeouts.Render);
    }

    [Theory]
    [InlineData(true, "From cache")]
    [InlineData(false, "Rendered in browser")]
    public void Given_A_Page_Its_Row_Says_How_It_Was_Got(bool isFromCache, string expected)
    {
        // Arrange
        _jobs.Pages.Add(Waiting with
        {
            State = JobPageState.Completed,
            Rung = FetchRung.Browser,
            IsFromCache = isFromCache
        });

        // Act
        var cut = Render<JobPagesTable>(parameters => parameters
            .Add(table => table.Detail, _jobs)
            .Add(table => table.JobId, JobId));
        cut.WaitForElement(".job-page-open");

        // Assert
        cut.Find(".data-table-body td.job-page-wide").TextContent.Trim().Should().Be(expected);
    }

    [Fact]
    public async Task Given_A_Page_That_Was_Fetched_Its_Row_Says_So_Where_It_Stands()
    {
        // Arrange
        _jobs.Pages.Add(Waiting);
        var cut = Render<JobPagesTable>(parameters => parameters
            .Add(table => table.Detail, _jobs)
            .Add(table => table.JobId, JobId)
            .Add(table => table.State, JobPageState.Pending)
            .Add(table => table.IsRunning, true)
            .Add(table => table.Host, "docs.example"));

        cut.WaitForElement(".job-page-open");
        _jobs.Pages[0] = Waiting with
        {
            State = JobPageState.Failed,
            DurationMs = 900,
            ErrorCode = "timeout",
            Error = "The page took too long."
        };

        // Act
        await cut.InvokeAsync(() =>
        {
            _feed.Publish(new LiveUpdate(LiveTopics.Job(JobId), JobId));
            _clock.Advance(TimeSpan.FromMilliseconds(500));
        });

        // Assert
        cut.WaitForAssertion(
            () => cut.Find(".data-table-body").TextContent.Should().Contain(JobPageState.Failed.ToString()), Timeouts.Render);
        cut.Find(".job-page-open").TextContent.Trim().Should().Be("/guides/a");
        _jobs.Listed.Should().ContainSingle();
    }
}
