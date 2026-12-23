using Crawlstone.Components.Ui.DataDisplay;
using Crawlstone.Tests.Components.Ui.DataDisplay.Support;

namespace Crawlstone.Tests.Components.Ui.DataDisplay;

public class KeysetPageCacheTests : DataDisplayTestBase
{
    private const int MaxWalk = KeysetPageCache<JobRow>.MaxWalk;

    private const int MaxLoadedRows = KeysetPageCache<JobRow>.MaxLoadedRows;

    // Pages of this size fill the cache in one walk
    private const int FullWalkPageSize = MaxLoadedRows / MaxWalk;

    [Fact]
    public async Task Given_Rows_Far_Ahead_One_Request_Walks_At_Most_MaxWalk_New_Pages()
    {
        // Arrange
        var jobs = DataDisplay.ManyJobs(DataDisplay.PageSize * (MaxWalk + 2));
        var source = new JobSource(jobs);
        using var cache = CacheOf(source, DataDisplay.PageSize);

        // Act
        await cache.EnsureAsync(start: jobs.Count - 1, count: 1, Ct);

        // Assert
        source.Requests.Should().HaveCount(MaxWalk);
        cache.Count.Should().Be(DataDisplay.PageSize * MaxWalk);
        cache.IsComplete.Should().BeFalse();
    }

    [Fact]
    public async Task Given_The_Same_Rows_Asked_For_Again_The_Walk_Goes_On_To_Them()
    {
        // Arrange
        var jobs = DataDisplay.ManyJobs(DataDisplay.PageSize * (MaxWalk + 2));
        using var cache = CacheOf(new JobSource(jobs), DataDisplay.PageSize);
        await cache.EnsureAsync(start: jobs.Count - 1, count: 1, Ct);

        // Act
        await cache.EnsureAsync(start: jobs.Count - 1, count: 1, Ct);

        // Assert
        cache.IsComplete.Should().BeTrue();
        cache.Slice(jobs.Count - 1, 1).Should().Equal(jobs[^1]);
    }

    [Fact]
    public async Task Given_A_Cancelled_Request_The_Walk_Stops_After_The_Page_In_Flight()
    {
        // Arrange
        var jobs = DataDisplay.ManyJobs(DataDisplay.PageSize * 4);

        var source = new JobSource(jobs)
        {
            LaterPagesGate = new TaskCompletionSource()
        };

        using var cache = CacheOf(source, DataDisplay.PageSize);
        using var request = new CancellationTokenSource();
        var walk = cache.EnsureAsync(start: 0, jobs.Count, request.Token);

        // Act
        await request.CancelAsync();
        source.LaterPagesGate.SetResult();
        await cache.EnsureAsync(start: 0, DataDisplay.PageSize * 2, Ct);

        // Assert
        await FluentActions.Awaiting(() => walk).Should().ThrowAsync<OperationCanceledException>();
        source.Requests.Should().HaveCount(2);
    }

    [Fact]
    public async Task Given_A_Page_Without_Rows_But_With_A_Cursor_The_Source_Ends_There()
    {
        // Arrange
        var source = new JobSource(DataDisplay.Jobs)
        {
            ReturnsNoRows = true
        };

        using var cache = CacheOf(source, DataDisplay.PageSize);

        // Act
        await cache.EnsureAsync(start: 0, DataDisplay.PageSize, Ct);

        // Assert
        source.Requests.Should().ContainSingle();
        cache.IsComplete.Should().BeTrue();
        cache.Count.Should().Be(0);
    }

    [Fact]
    public async Task Given_A_Page_That_Names_Its_Own_Cursor_Again_The_Source_Ends_There()
    {
        // Arrange
        var jobs = DataDisplay.ManyJobs(DataDisplay.PageSize * 4);

        var source = new JobSource(jobs)
        {
            RepeatsCursor = true
        };

        using var cache = CacheOf(source, DataDisplay.PageSize);

        // Act
        await cache.EnsureAsync(start: 0, jobs.Count, Ct);

        // Assert
        source.Requests.Should().HaveCount(2);
        cache.IsComplete.Should().BeTrue();
    }

    [Fact]
    public async Task Given_More_Rows_Than_The_Limit_It_Drops_The_Pages_Farthest_From_The_Rows_Asked_For()
    {
        // Arrange
        var jobs = DataDisplay.ManyJobs(MaxLoadedRows + FullWalkPageSize * 2);
        using var cache = CacheOf(new JobSource(jobs), FullWalkPageSize);
        await cache.EnsureAsync(start: jobs.Count - 1, count: 1, Ct);

        // Act
        await cache.EnsureAsync(start: jobs.Count - 1, count: 1, Ct);

        // Assert
        cache.Slice(FullWalkPageSize, FullWalkPageSize * 2).Should().BeEmpty();
        cache.Slice(FullWalkPageSize * 3, 1).Should().Equal(jobs[FullWalkPageSize * 3]);
        cache.Slice(jobs.Count - 1, 1).Should().Equal(jobs[^1]);
    }

    [Fact]
    public async Task Given_A_Dropped_Page_Asked_For_Again_It_Fetches_It_From_Its_Cursor()
    {
        // Arrange
        var jobs = DataDisplay.ManyJobs(MaxLoadedRows + FullWalkPageSize * 2);
        var source = new JobSource(jobs);
        using var cache = CacheOf(source, FullWalkPageSize);
        await WalkToEndAsync(cache, jobs.Count);

        // Act
        await cache.EnsureAsync(start: FullWalkPageSize, count: 1, Ct);

        // Assert
        source.Requests[^1].Cursor.Should().Be($"{FullWalkPageSize}");
        cache.Slice(FullWalkPageSize, FullWalkPageSize)
            .Should().Equal(jobs.Skip(FullWalkPageSize).Take(FullWalkPageSize));
        cache.Slice(jobs.Count - 1, 1).Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Source_That_Grew_The_First_Page_Still_Holds_The_Rows_Before_The_Second()
    {
        // Arrange
        var jobs = DataDisplay
            .ManyJobs(MaxLoadedRows + FullWalkPageSize * 2)
            .ToList();
        var first = jobs
            .Take(FullWalkPageSize)
            .ToList();

        using var cache = CacheOf(new JobSource(jobs), FullWalkPageSize);
        await WalkToEndAsync(cache, jobs.Count);
        jobs.InsertRange(0, DataDisplay.Jobs);

        // Act
        await cache.EnsureAsync(start: 0, count: 1, Ct);

        // Assert
        cache.Slice(0, FullWalkPageSize).Should().Equal(first);
    }

    [Fact]
    public async Task Given_A_Dropped_Page_That_Comes_Back_Short_It_Fails()
    {
        // Arrange
        var jobs = DataDisplay
            .ManyJobs(MaxLoadedRows + FullWalkPageSize * 2)
            .ToList();

        using var cache = CacheOf(new JobSource(jobs), FullWalkPageSize);
        await WalkToEndAsync(cache, jobs.Count);
        jobs.RemoveRange(FullWalkPageSize * 3 / 2, jobs.Count - FullWalkPageSize * 3 / 2);

        // Act
        await cache.EnsureAsync(start: FullWalkPageSize, count: 1, Ct);

        // Assert
        cache.Failed.Should().BeTrue();
        cache.Slice(FullWalkPageSize, 1).Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Live_Page_Dropped_And_Rows_That_Left_The_Filter_It_Comes_Back_By_Id_In_Place()
    {
        // Arrange
        var jobs = LiveJobSource.RunningJobs(MaxLoadedRows + FullWalkPageSize * 2);
        var source = new LiveJobSource(jobs)
        {
            Listed = LiveJobSource.Running
        };

        using var cache = await WalkedLiveCacheAsync(source, jobs.Count);
        for (var index = FullWalkPageSize; index < jobs.Count; index++) source.Finish(index);

        // Act
        await cache.EnsureAsync(start: FullWalkPageSize, count: 1, Ct);

        // Assert
        cache.Failed.Should().BeFalse();
        cache.Slice(FullWalkPageSize, FullWalkPageSize)
            .Should().Equal(jobs
                .Skip(FullWalkPageSize)
                .Take(FullWalkPageSize)
                .Select(job => job with { State = LiveJobSource.Done }));
        source.Reads.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_A_Live_Page_Dropped_And_A_Row_Deleted_Meanwhile_Its_Place_Stays_And_Says_Gone()
    {
        // Arrange
        var jobs = LiveJobSource.RunningJobs(MaxLoadedRows + FullWalkPageSize * 2);
        var source = new LiveJobSource(jobs);
        using var cache = await WalkedLiveCacheAsync(source, jobs.Count);
        source.Delete(FullWalkPageSize);

        // Act
        await cache.EnsureAsync(start: FullWalkPageSize, count: 1, Ct);

        // Assert
        cache.Failed.Should().BeFalse();
        cache.IsGone(FullWalkPageSize).Should().BeTrue();
        cache.IsGone(FullWalkPageSize + 1).Should().BeFalse();
        cache.Slice(FullWalkPageSize + 1, 1).Should().Equal(jobs[FullWalkPageSize + 1]);
        cache.StaleIds(FullWalkPageSize, 2, version: 1).Should().Equal(jobs[FullWalkPageSize + 1].Id);
    }

    [Fact]
    public async Task Given_A_Source_That_Grew_While_Its_Last_Page_Was_On_The_Way_The_Walk_Goes_On()
    {
        // Arrange
        var source = new LiveJobSource(LiveJobSource.RunningJobs(2)) { PageGate = new TaskCompletionSource() };
        using var cache = new KeysetPageCache<LiveJob>(source.ProvideAsync, new DataTableRequest(null, 10, null));
        var walk = cache.EnsureAsync(0, 10, Ct);
        source.Append(3);

        // Act
        cache.Grow(5);
        source.PageGate.SetResult();
        await walk;

        // Assert
        cache.Count.Should().Be(5);
        cache.IsComplete.Should().BeTrue();
    }

    private static async Task<KeysetPageCache<LiveJob>> WalkedLiveCacheAsync(LiveJobSource source, int count)
    {
        var cache = new KeysetPageCache<LiveJob>(
            source.ProvideAsync, new DataTableRequest(Cursor: null, FullWalkPageSize, Sort: null), source.Refresh);
        while (!cache.IsComplete) await cache.EnsureAsync(start: count - 1, count: 1, Ct);

        return cache;
    }

    private static KeysetPageCache<JobRow> CacheOf(JobSource source, int pageSize) =>
        new(source.ProvideAsync, new DataTableRequest(Cursor: null, pageSize, Sort: null));

    // Asks for the last row until the walk reached it, a step a request, as the table asks again after each step
    private static async Task WalkToEndAsync(KeysetPageCache<JobRow> cache, int count)
    {
        while (!cache.IsComplete)
        {
            await cache.EnsureAsync(start: count - 1, count: 1, Ct);
        }
    }
}
