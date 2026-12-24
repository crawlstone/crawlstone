using Crawlstone.Components.Live;
using Crawlstone.Components.Ui.DataDisplay;
using Crawlstone.Infrastructure.Live;
using Crawlstone.Tests.Components.Live.Support;
using Crawlstone.Tests.Components.Ui.DataDisplay.Support;
using Crawlstone.Tests.Infrastructure.Live.Support;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Tests.Components.Live;

public sealed class LiveRowsTests : UnitTestBase, IDisposable
{
    private const int New = 3;

    private static readonly DataTableRequest First = new(Cursor: null, Count: 2, Sort: null);

    private readonly WarningRecorder<LiveFeed> _logger = new();

    private readonly LiveFeed _feed;

    private readonly FakeTimeProvider _time = new();

    private readonly LiveRows<JobRow> _rows;

    private int _counts;

    private int _renders;

    private TaskCompletionSource? _countGate;

    public LiveRowsTests()
    {
        _feed = new LiveFeed(_logger);
        _rows = new LiveRows<JobRow>(_feed, _time, LiveTopics.Jobs, work => work(), () => _renders++);
    }

    [Fact]
    public async Task Counts_What_Came_Since_The_First_Page()
    {
        // Arrange
        _rows.Show(new JobSource(Data.DataDisplay.Jobs).ProvideAsync, CountAsync);
        await _rows.Provider!(First, Ct);

        // Act
        Publish();

        // Assert
        _rows.NewCount.Should().Be(New);
        _renders.Should().Be(1);
    }

    [Fact]
    public async Task Given_New_Rows_Shown_While_They_Are_Counted_None_Is_Left_To_Offer()
    {
        // Arrange
        _countGate = new TaskCompletionSource();
        _rows.Show(new JobSource(Data.DataDisplay.Jobs).ProvideAsync, CountAsync);
        await _rows.Provider!(First, Ct);
        Publish();

        // Act
        _rows.ShowNew();
        await _rows.Provider!(First, Ct);
        _countGate.SetResult();

        // Assert
        _counts.Should().Be(1);
        _rows.NewCount.Should().Be(0);
        _renders.Should().Be(0);
    }

    [Fact]
    public async Task Given_A_Table_That_Loads_Its_First_Page_Again_The_Count_Starts_Over()
    {
        // Arrange
        _rows.Show(new JobSource(Data.DataDisplay.Jobs).ProvideAsync, CountAsync);
        await _rows.Provider!(First, Ct);
        Publish();

        // Act
        await _rows.Provider!(First, Ct);

        // Assert
        _rows.NewCount.Should().Be(0);
        _renders.Should().Be(2);
    }

    [Fact]
    public async Task Given_A_First_Page_That_Another_Replaced_It_Never_Lands()
    {
        // Arrange
        var source = new JobSource(Data.DataDisplay.Jobs)
        {
            Gate = new TaskCompletionSource()
        };

        using var replaced = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        _rows.Show(source.ProvideAsync, CountAsync);
        var loading = _rows.Provider!(First, replaced.Token).AsTask();

        // Act
        await replaced.CancelAsync();
        source.Gate.SetResult();
        var landing = () => loading;
        await landing.Should().ThrowAsync<OperationCanceledException>();
        Publish();

        // Assert
        _counts.Should().Be(0);
    }

    [Fact]
    public async Task Given_A_Page_That_Closed_While_News_Was_Counted_It_Renders_Nothing()
    {
        // Arrange
        _countGate = new TaskCompletionSource();
        _rows.Show(new JobSource(Data.DataDisplay.Jobs).ProvideAsync, CountAsync);
        await _rows.Provider!(First, Ct);
        Publish();

        // Act
        _rows.Dispose();
        _countGate.SetResult();
        Publish();

        // Assert
        _counts.Should().Be(1);
        _renders.Should().Be(0);
    }

    [Fact]
    public async Task Given_A_Count_Held_Across_A_Retry_Of_The_Same_Filter_Nothing_Is_Offered()
    {
        // Arrange
        _countGate = new TaskCompletionSource();
        _rows.Show(new JobSource(Data.DataDisplay.Jobs).ProvideAsync, CountAsync);
        await _rows.Provider!(First, Ct);
        Publish();

        // Act
        await _rows.Provider!(First, Ct);
        _countGate.SetResult();

        // Assert
        _rows.NewCount.Should().Be(0);
        _renders.Should().Be(0);
    }

    [Fact]
    public async Task Given_News_During_A_Load_Whose_Count_Then_Fails_The_Failure_Is_Logged()
    {
        // Arrange
        var source = new JobSource(Data.DataDisplay.Jobs)
        {
            Gate = new TaskCompletionSource()
        };

        _rows.Show(source.ProvideAsync, FailingCountAsync);
        var loading = _rows.Provider!(First, Ct).AsTask();
        Publish();

        // Act
        source.Gate.SetResult();
        await loading;
        _time.Advance(TimeSpan.FromMilliseconds(500));

        // Assert
        _logger.All.Should().ContainSingle();
    }

    private Task<int> FailingCountAsync(DataTablePage<JobRow> page, int atMost, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("The database is away.");

    private void Publish()
    {
        _feed.Publish(new LiveUpdate(LiveTopics.Jobs));
        _time.Advance(TimeSpan.FromMilliseconds(500));
    }

    private async Task<int> CountAsync(DataTablePage<JobRow> page, int atMost, CancellationToken cancellationToken)
    {
        _counts++;
        if (_countGate is { } gate) await gate.Task;

        return New;
    }

    public void Dispose() => _rows.Dispose();
}
