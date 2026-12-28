using Crawlstone.Engine.Infrastructure.LiveData;
using Crawlstone.Engine.Tests.Infrastructure.LiveData.Support;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Infrastructure.LiveData;

public sealed class LiveRefreshTests : UnitTestBase, IDisposable
{
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(500);

    private readonly WarningRecorder<LiveFeed> _logger = new();

    private readonly FakeTimeProvider _time = new();

    private readonly LiveFeed _feed;

    private readonly LiveRefresh _live;

    private int _refreshes;

    private int _running;

    // How many of the next refreshes fail
    private int _failures;

    private int _mostRunning;

    private CancellationToken _token;

    // What a refresh waits for; none ends at once
    private TaskCompletionSource? _gate;

    public LiveRefreshTests()
    {
        _feed = new LiveFeed(_logger);
        _live = new LiveRefresh(_feed, _time, Interval, RefreshAsync, LiveTopics.Requests);
    }

    [Fact]
    public void Given_Many_Updates_At_Once_One_Refresh_Answers_Them()
    {
        // Act
        Publish(20);
        _time.Advance(Interval);
        _time.Advance(Interval);

        // Assert
        _refreshes.Should().Be(1);
    }

    [Fact]
    public void Given_A_Slow_Refresh_Under_Steady_Traffic_No_Second_One_Runs_Beside_It()
    {
        // Arrange
        _gate = new TaskCompletionSource();

        // Act
        for (var second = 0; second < 4; second++)
        {
            Publish(20);
            _time.Advance(Interval);
        }

        // Assert
        _refreshes.Should().Be(1);
        _mostRunning.Should().Be(1);
    }

    [Fact]
    public void Given_Updates_During_A_Refresh_One_More_Answers_Them_After_The_Interval()
    {
        // Arrange
        _gate = new TaskCompletionSource();
        Publish(1);
        _time.Advance(Interval);
        Publish(20);
        _time.Advance(Interval);

        // Act
        _gate.SetResult();
        var atOnce = _refreshes;
        _time.Advance(Interval);
        var afterInterval = _refreshes;
        _time.Advance(Interval);

        // Assert
        atOnce.Should().Be(1);
        afterInterval.Should().Be(2);
        _refreshes.Should().Be(2);
    }

    [Fact]
    public async Task Given_A_Refresh_That_Never_Answers_It_Ends_At_The_Limit_And_The_Next_Update_Tries_Again()
    {
        // Arrange
        _gate = new TaskCompletionSource();
        Publish(1);
        _time.Advance(Interval);

        // Act
        _time.Advance(LiveRefresh.Limit);
        var failure = await _logger.Warned.WaitAsync(Timeouts.Tracked, TimeProvider.System, Ct);
        Publish(1);
        _time.Advance(Interval);

        // Assert
        failure.Should().BeOfType<TimeoutException>();
        _refreshes.Should().Be(2);
        _mostRunning.Should().Be(1);
    }

    [Fact]
    public void Given_Updates_During_A_Refresh_That_Fails_They_Still_Get_Their_Turn()
    {
        // Arrange
        _gate = new TaskCompletionSource();
        Publish(1);
        _time.Advance(Interval);
        Publish(1);

        // Act
        _gate.SetException(new InvalidOperationException("The database is away."));
        _gate = null;
        _time.Advance(Interval);

        // Assert
        _refreshes.Should().Be(2);
    }

    [Fact]
    public void Given_Two_Refreshes_That_Fail_Under_Updates_Each_Is_Logged()
    {
        // Arrange
        _gate = new TaskCompletionSource();
        Publish(1);
        _time.Advance(Interval);
        Publish(1);
        var first = _gate;
        _gate = new TaskCompletionSource();

        // Act
        first.SetException(new InvalidOperationException("The database is away."));
        _time.Advance(Interval);
        _gate.SetException(new InvalidOperationException("Still away."));

        // Assert
        _logger.All.Should().HaveCount(2);
    }

    [Fact]
    public void Given_The_Last_Refresh_Fails_It_Is_Asked_Again_Ever_Later_Until_It_Succeeds()
    {
        // Arrange
        _failures = 2;
        Publish(1);

        // Act
        _time.Advance(Interval);
        var first = _refreshes;
        _time.Advance(TimeSpan.FromSeconds(1));
        _time.Advance(Interval);
        var second = _refreshes;
        _time.Advance(TimeSpan.FromSeconds(1));
        _time.Advance(Interval);
        var early = _refreshes;
        _time.Advance(TimeSpan.FromSeconds(1));
        _time.Advance(Interval);
        var third = _refreshes;
        PassTime(TimeSpan.FromHours(1));

        // Assert
        new[] { first, second, early, third, _refreshes }.Should().Equal(1, 2, 2, 3, 3);
    }

    [Fact]
    public void Given_Refreshes_That_Always_Fail_It_Gives_Up_Until_The_Next_Update()
    {
        // Arrange
        _failures = int.MaxValue;
        Publish(1);
        PassTime(TimeSpan.FromHours(1));
        var givenUpAt = _refreshes;

        // Act
        Publish(1);
        PassTime(TimeSpan.FromHours(1));

        // Assert
        givenUpAt.Should().Be(1 + LiveRefresh.MostRetries);
        _refreshes.Should().Be(2 * givenUpAt);
    }

    [Fact]
    public void Given_A_Page_That_Is_Gone_Its_Refresh_Ends_And_None_Follows()
    {
        // Arrange
        _gate = new TaskCompletionSource();
        Publish(1);
        _time.Advance(Interval);
        Publish(1);

        // Act
        _live.Dispose();
        _time.Advance(Interval);
        Publish(1);
        _time.Advance(Interval);

        // Assert
        _refreshes.Should().Be(1);
        _running.Should().Be(0);
        _logger.Warned.IsCompleted.Should().BeFalse();
        _token.IsCancellationRequested.Should().BeTrue();
    }

    private void PassTime(TimeSpan time)
    {
        for (var passed = TimeSpan.Zero; passed < time; passed += Interval)
        {
            _time.Advance(Interval);
        }
    }

    private void Publish(int times)
    {
        for (var time = 0; time < times; time++)
        {
            _feed.Publish(new LiveUpdate(LiveTopics.Requests));
        }
    }

    private async Task RefreshAsync(CancellationToken cancellationToken)
    {
        _token = cancellationToken;
        _refreshes++;
        _mostRunning = Math.Max(_mostRunning, ++_running);

        try
        {
            if (_failures > 0)
            {
                _failures--;
                throw new InvalidOperationException("The database is away.");
            }

            if (_gate is { } gate) await gate.Task.WaitAsync(cancellationToken);
        }
        finally
        {
            _running--;
        }
    }

    public void Dispose() => _live.Dispose();
}
