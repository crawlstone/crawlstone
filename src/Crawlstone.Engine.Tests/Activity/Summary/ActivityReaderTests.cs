using System.Reflection;
using System.Text.Json;
using Crawlstone.Engine.Activity;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Activity.Queries;
using Crawlstone.Engine.Activity.Summary;
using Crawlstone.Engine.Infrastructure.Critterstack.Persistence;
using Crawlstone.Engine.Jobs.Projections;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Engine.Proxies;
using Crawlstone.Engine.Proxies.Health;
using Crawlstone.Engine.Proxies.ValueObjects;
using Crawlstone.Engine.Tests.Activity.Support;
using Marten;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Activity.Summary;

public class ActivityReaderTests(ActivityFixture fixture) : ActivityTestBase(fixture), IAsyncLifetime
{
    private const string SearchUnavailable = "search_unavailable";

    private static readonly ActivityNotice SearchIsDown =
        new("Search is unavailable.", "/playground", "Try a search");

    private static readonly ActivityNotice ProxiesAreDown =
        new("All proxies are unavailable.", "/proxies", "Open proxies");

    private DateTimeOffset Now => Fixture.Clock.GetUtcNow();

    // One of the test's own, since the host's keeps a summary for a while
    private ActivityReader Reader => field ??= ActivatorUtilities.CreateInstance<ActivityReader>(Host.Services);

    // Notices and running jobs are those of the whole database
    public async ValueTask InitializeAsync()
    {
        await WipeAsync<RequestRecord>();
        await WipeAsync<ProxyEndpoint>();
        await WipeAsync<ProxyHealth>();
        await WipeAsync<JobProgress>();
        await WipeAsync<Job>();
        Host.Services.GetRequiredService<ProxyCatalog>().Invalidate();
    }

    [Fact]
    public async Task Counts_The_Last_Day_By_The_Hour_And_Groups_Its_Failures()
    {
        // Arrange
        await StoreAsync(Failure("timeout", Now), Failure("timeout", Now));

        // Act
        var summary = await Reader.GetSummaryAsync(Ct);

        // Assert
        summary.Hours.Should().HaveCount(25);
        summary.Hours[^1].Failed.Should().Be(2);
        summary.Failures.Should().Equal(new FailureGroup("timeout", "shop.example", 2));
        summary.Median.Should().NotBeNull();
    }

    [Fact]
    public async Task Given_Keys_Only_Their_Requests_Are_Counted()
    {
        // Arrange
        var (one, two, other) = (NewId(), NewId(), NewId());
        await StoreAsync(
            Failure("timeout", Now) with { KeyId = one, DurationMs = 100 },
            Failure("timeout", Now) with { KeyId = two, DurationMs = 100 },
            Failure("blocked", Now) with { KeyId = other, DurationMs = 9000 },
            Failure("blocked", Now) with { KeyId = null, DurationMs = 9000 });

        // Act
        var summary = await Reader.GetSummaryAsync([one, two], Ct);

        // Assert
        summary.Total.Should().Be(2);
        summary.Median.Should().Be(TimeSpan.FromMilliseconds(100));
        summary.Failures.Should().Equal(new FailureGroup("timeout", "shop.example", 2));
    }

    [Fact]
    public async Task Given_No_Keys_Nothing_Is_Counted()
    {
        // Arrange
        await StoreAsync(Failure("timeout", Now));

        // Act
        var summary = await Reader.GetSummaryAsync([], Ct);

        // Assert
        summary.Total.Should().Be(0);
        summary.Median.Should().BeNull();
        summary.Failures.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_Failures_Around_A_Day_Ago_It_Counts_Those_Their_Link_Opens()
    {
        // Arrange
        await StoreAsync(
            Failure("timeout", Now.AddHours(-24).AddMinutes(10)),
            Failure("timeout", Now.AddHours(-24).AddMinutes(-10)));

        var linked = new RequestFilter
        {
            Outcome = RequestOutcome.Failed,
            Window = TimeSpan.FromHours(24)
        };

        // Act
        var summary = await Reader.GetSummaryAsync(Ct);
        var opened = await Host.Services.GetRequiredService<IRequestLogReader>().ListAsync(linked, null, 10, Ct);

        // Assert
        opened.Records.Should().ContainSingle();
        summary.Failures.Should().Equal(new FailureGroup("timeout", "shop.example", 1));
        summary.Total.Should().Be(1);
    }

    [Fact]
    public async Task Given_A_Minute_Past_The_Hour_The_Hours_Hold_The_Whole_Last_Day()
    {
        // Arrange
        var now = Now;
        Fixture.Clock.Advance(TimeSpan.FromMinutes(40));
        await StoreAsync(Failure("timeout", now.AddHours(-23)), Failure("timeout", now.AddHours(-24).AddMinutes(50)));

        // Act
        var summary = await Reader.GetSummaryAsync(Ct);

        // Assert
        summary.Total.Should().Be(2);
        summary.Failures.Sum(group => group.Count).Should().Be(summary.Failed);
        summary.Hours[0].Failed.Should().Be(1);
    }

    // Two threads share the reader, and a value of several words can be read while another writes half of it
    [Fact]
    public void Its_Cache_Is_One_Reference()
    {
        // Act
        var changing = typeof(ActivityReader)
            .GetFields(BindingFlags.Instance | BindingFlags.NonPublic)
            .Where(field => !field.IsInitOnly && !field.Name.StartsWith('<'))
            .ToList();

        // Assert
        changing.Should().ContainSingle();
        changing[0].FieldType.IsValueType.Should().BeFalse();
    }

    [Fact]
    public async Task Given_Two_Failed_Searches_In_A_Row_Search_Is_Not_Called_Down()
    {
        // Arrange
        await StoreAsync(FailedSearch(minutesAgo: 1), FailedSearch(minutesAgo: 2));

        // Act
        var notices = await Reader.ListNoticesAsync(Ct);

        // Assert
        notices.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_Three_Failed_Searches_In_A_Row_It_Says_That_Search_Is_Down()
    {
        // Arrange
        await StoreAsync(
            FailedSearch(minutesAgo: 1),
            FailedSearch(minutesAgo: 2),
            FailedSearch(minutesAgo: 3));

        // Act
        var notices = await Reader.ListNoticesAsync(Ct);

        // Assert
        notices.Should().Equal(SearchIsDown);
    }

    [Fact]
    public async Task Given_A_Search_That_Worked_Since_Search_Is_Not_Called_Down()
    {
        // Arrange
        var worked = RequestRecords.WithId(NewId()) with
        {
            Kind = RequestKind.Search,
            At = Now
        };

        await StoreAsync(
            worked,
            FailedSearch(minutesAgo: 1),
            FailedSearch(minutesAgo: 2),
            FailedSearch(minutesAgo: 3));

        // Act
        var notices = await Reader.ListNoticesAsync(Ct);

        // Assert
        notices.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_Failed_Searches_Of_An_Hour_Ago_Search_Is_Not_Called_Down()
    {
        // Arrange
        await StoreAsync(
            FailedSearch(minutesAgo: 60),
            FailedSearch(minutesAgo: 61),
            FailedSearch(minutesAgo: 62));

        // Act
        var notices = await Reader.ListNoticesAsync(Ct);

        // Assert
        notices.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_Enabled_Proxies_That_All_Rest_It_Says_That_They_Are_Down()
    {
        // Arrange
        var resting = ProxyOf("one", enabled: true);
        await StoreAsync(resting, ProxyOf("two", enabled: false));
        await StoreAsync(RestOf(resting));

        // Act
        var notices = await Reader.ListNoticesAsync(Ct);

        // Assert
        notices.Should().Equal(ProxiesAreDown);
    }

    [Fact]
    public async Task Given_A_Proxy_That_Works_Beside_One_That_Rests_It_Says_Nothing()
    {
        // Arrange
        var resting = ProxyOf("one", enabled: true);
        await StoreAsync(resting, ProxyOf("two", enabled: true));
        await StoreAsync(RestOf(resting));

        // Act
        var notices = await Reader.ListNoticesAsync(Ct);

        // Assert
        notices.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_Proxies_That_Are_All_Switched_Off_It_Says_Nothing()
    {
        // Arrange
        await StoreAsync(ProxyOf("one", enabled: false));

        // Act
        var notices = await Reader.ListNoticesAsync(Ct);

        // Assert
        notices.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_No_Proxy_It_Says_Nothing()
    {
        // Act
        var notices = await Reader.ListNoticesAsync(Ct);

        // Assert
        notices.Should().BeEmpty();
    }

    [Fact]
    public async Task Lists_The_Jobs_That_Run_With_Their_Progress()
    {
        // Arrange
        var running = JobOf(JobStatus.Running);
        var progress = new JobProgress
        {
            Id = running.Id,
            Status = JobStatus.Running,
            Discovered = 10,
            Pending = 5,
            Completed = 3,
            Failed = 2,
            LastProgressAt = Now
        };

        await StoreAsync(running, JobOf(JobStatus.Completed));
        await StoreAsync(progress);

        // Act
        var jobs = await Reader.ListRunningJobsAsync(Ct);

        // Assert
        jobs.Should().Equal(new RunningJob(running.Id, RequestKind.Crawl, "docs.example", Done: 5, Total: 10));
    }

    private Guid NewId() => Host.Services.GetRequiredService<Ids>().New();

    private RequestRecord Failure(string code, DateTimeOffset at) =>
        RequestRecords.WithId(NewId()) with
        {
            At = at,
            Host = "shop.example",
            Outcome = RequestOutcome.Failed,
            ErrorCode = code
        };

    private RequestRecord FailedSearch(int minutesAgo) =>
        Failure(SearchUnavailable, Now.AddMinutes(-minutesAgo)) with
        {
            Kind = RequestKind.Search,
            Host = null
        };

    private ProxyEndpoint ProxyOf(string name, bool enabled) =>
        new(
            Id: NewId(),
            Label: name,
            Scheme: ProxyScheme.Http,
            Host: $"{name}.example",
            Port: 8080,
            User: null,
            PasswordProtected: null,
            Country: null,
            Note: null,
            Enabled: enabled,
            AddedAt: Now
        );

    private ProxyHealth RestOf(ProxyEndpoint proxy) =>
        new(proxy.Id)
        {
            RestUntil = Now.AddHours(1)
        };

    private Job JobOf(JobStatus status) =>
        new()
        {
            Id = NewId(),
            Kind = JobKind.Crawl,
            Status = status,
            Url = new Uri("https://docs.example/"),
            Host = "docs.example",
            Request = JsonSerializer.SerializeToElement(new { }),
            ProtectedRequest = "",
            StartedBy = Member.Name,
            StartedAt = Now
        };

    private async Task StoreAsync<T>(params T[] documents) where T : notnull
    {
        await using var session = NewSession();
        session.Store(documents);
        await session.SaveChangesAsync(Ct);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
