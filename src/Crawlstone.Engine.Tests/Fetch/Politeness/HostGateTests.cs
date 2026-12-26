using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Options;
using Crawlstone.Engine.Fetch.Politeness;
using Crawlstone.Engine.Tests.Testing.Options;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Fetch.Politeness;

public class HostGateTests : UnitTestBase, IDisposable
{
    private const string Host = "polite.example";

    private static readonly TimeSpan Gap = TimeSpan.FromMilliseconds(250);

    private readonly FakeTimeProvider _time = new();

    private readonly FixedOptions<FetchingOptions> _options = new(new FetchingOptions
    {
        HostDelayMs = 0,
        HostConcurrency = 2
    });

    private readonly HostGate _gate;

    public HostGateTests() => _gate = new HostGate(new NetworkClock(_time), _options);

    public void Dispose() => _gate.Dispose();

    [Fact]
    public async Task Given_All_Places_Taken_The_Next_One_Waits_Until_One_Is_Given_Back()
    {
        // Arrange
        using var first = await EnterAsync();
        using var second = await EnterAsync();

        // Act
        var third = EnterAsync();
        var waited = !third.IsCompleted;
        first.Dispose();
        using var entered = await third;

        // Assert
        waited.Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_Slot_Given_Back_Twice_It_Frees_One_Place()
    {
        // Arrange
        var first = await EnterAsync();
        using var second = await EnterAsync();
        first.Dispose();
        first.Dispose();
        using var third = await EnterAsync();

        // Act
        var fourth = EnterAsync();

        // Assert
        fourth.IsCompleted.Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Host_Written_With_A_Trailing_Dot_It_Shares_The_Places()
    {
        // Arrange
        using var first = await EnterAsync();
        using var second = await EnterAsync();

        // Act
        var third = _gate.EnterAsync($"{Host}.", TimeSpan.Zero, Ct);

        // Assert
        third.IsCompleted.Should().BeFalse();
    }

    [Fact]
    public async Task Given_Another_Host_Its_Places_Are_Its_Own()
    {
        // Arrange
        using var first = await EnterAsync();
        using var second = await EnterAsync();

        // Act
        var other = _gate.EnterAsync("other.example", TimeSpan.Zero, Ct);

        // Assert
        other.IsCompletedSuccessfully.Should().BeTrue();
    }

    [Fact]
    public async Task Given_Several_Waiting_They_Enter_In_Their_Order()
    {
        // Arrange
        _options.Value.HostConcurrency = 1;
        var running = await EnterAsync();
        var first = EnterAsync();
        var second = EnterAsync();

        // Act
        running.Dispose();
        var entered = await first;
        var secondWaited = !second.IsCompleted;
        entered.Dispose();
        using var last = await second;

        // Assert
        secondWaited.Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_Delay_The_Next_Start_Comes_No_Sooner()
    {
        // Arrange
        _options.Value.HostDelayMs = (int)Gap.TotalMilliseconds;
        using var first = await EnterAsync();

        // Act
        var second = EnterAsync();
        _time.Advance(Gap - TimeSpan.FromMilliseconds(1));
        var waited = !second.IsCompleted;
        _time.Advance(TimeSpan.FromMilliseconds(1));
        using var entered = await second;

        // Assert
        waited.Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_Longer_Delay_Than_The_Setting_It_Counts()
    {
        // Arrange
        var longer = Gap * 4;
        _options.Value.HostDelayMs = (int)Gap.TotalMilliseconds;
        using var first = await EnterAsync();

        // Act
        var second = _gate.EnterAsync(Host, longer, Ct);
        _time.Advance(Gap);
        var waited = !second.IsCompleted;
        _time.Advance(longer - Gap);
        using var entered = await second;

        // Assert
        waited.Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_Closed_Host_Nobody_Starts_Until_Its_Time_Is_Over()
    {
        // Arrange
        _gate.Close(Host, TimeSpan.FromSeconds(20));
        _gate.Close(Host, TimeSpan.FromSeconds(5));

        // Act
        var entry = EnterAsync();
        _time.Advance(TimeSpan.FromSeconds(19));
        var waited = !entry.IsCompleted;
        _time.Advance(TimeSpan.FromSeconds(1));
        using var entered = await entry;

        // Assert
        waited.Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_Host_Closed_For_An_Hour_It_Opens_After_A_Minute()
    {
        // Arrange
        _gate.Close(Host, TimeSpan.FromHours(1));

        // Act
        var entry = EnterAsync();
        _time.Advance(TimeSpan.FromSeconds(60));
        using var entered = await entry;

        // Assert
        entered.Should().NotBeNull();
    }

    [Fact]
    public async Task Given_A_Waiter_That_Gives_Up_The_One_Behind_It_Moves_Up()
    {
        // Arrange
        using var leaving = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        _options.Value.HostConcurrency = 1;
        var running = await EnterAsync();
        var first = _gate.EnterAsync(Host, TimeSpan.Zero, leaving.Token);
        var second = EnterAsync();

        // Act
        await leaving.CancelAsync();
        running.Dispose();
        using var entered = await second;
        var give = () => first;

        // Assert
        await give.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task Given_A_Slow_Waiter_That_Gives_Up_A_Faster_One_Starts_At_Once()
    {
        // Arrange
        using var leaving = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        using var running = await EnterAsync();
        var slow = _gate.EnterAsync(Host, TimeSpan.FromSeconds(30), leaving.Token);
        var fast = EnterAsync();

        // Act
        await leaving.CancelAsync();
        using var entered = await fast;
        var give = () => slow;

        // Assert
        await give.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task Given_Many_Entering_And_Giving_Up_At_Once_Every_Place_Comes_Back()
    {
        // Arrange
        var visits = Enumerable.Range(0, 500).Select(VisitAsync);

        // Act
        await Task.WhenAll(visits);
        var first = EnterAsync();
        var second = EnterAsync();

        // Assert
        first.IsCompletedSuccessfully.Should().BeTrue();
        second.IsCompletedSuccessfully.Should().BeTrue();
    }

    [Fact]
    public async Task Given_An_Idle_Host_It_Is_Forgotten_After_Ten_Minutes()
    {
        // Arrange
        var visit = await EnterAsync();
        using var busy = await _gate.EnterAsync("busy.example", TimeSpan.Zero, Ct);
        visit.Dispose();

        // Act
        _time.Advance(TimeSpan.FromMinutes(9));
        var before = _gate.KnownHosts;
        _time.Advance(TimeSpan.FromMinutes(2));
        var after = _gate.KnownHosts;

        // Assert
        after.Should().Be(1);
        before.Should().Be(2);
    }

    private Task<HostSlot> EnterAsync() => _gate.EnterAsync(Host, TimeSpan.Zero, Ct);

    // Every third one gives up at some point between joining and leaving
    private async Task VisitAsync(int number)
    {
        using var leaving = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        await Task.Yield();
        var entry = _gate.EnterAsync(Host, TimeSpan.Zero, leaving.Token);
        if (number % 3 == 0) await leaving.CancelAsync();

        try
        {
            using var slot = await entry;
            await Task.Yield();
        }
        catch (OperationCanceledException) when (leaving.IsCancellationRequested)
        {
            // Left before its turn
        }
    }
}
