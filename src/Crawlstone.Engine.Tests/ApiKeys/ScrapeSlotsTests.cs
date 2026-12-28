using Crawlstone.Engine.ApiKeys;
using Crawlstone.Engine.ApiKeys.Limits;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.ApiKeys.Support;

namespace Crawlstone.Engine.Tests.ApiKeys;

public sealed class ScrapeSlotsTests : UnitTestBase, IDisposable
{
    private readonly OptionsMonitorStub<LimitsOptions> _limits = new(LimitsOf(running: 1, waiting: 1));

    private readonly ScrapeSlots _slots;

    public ScrapeSlotsTests() => _slots = new ScrapeSlots(_limits);

    [Fact]
    public async Task Given_Every_Slot_Taken_The_Next_Scrape_Waits_Until_One_Is_Free()
    {
        // Arrange
        var running = await _slots.EnterAsync(Ct);

        // Act
        var waiting = _slots.EnterAsync(Ct);
        var startedEarly = waiting.IsCompleted;
        running.Dispose();
        using var started = await waiting;

        // Assert
        startedEarly.Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Full_Queue_The_Next_Scrape_Is_Refused_With_A_Time_To_Come_Back()
    {
        // Arrange
        using var running = await _slots.EnterAsync(Ct);
        var waiting = _slots.EnterAsync(Ct);

        // Act
        var exception = await Record.ExceptionAsync(() => _slots.EnterAsync(Ct));

        // Assert
        exception.Assert.Refused(ErrorCode.RateLimited);
        waiting.IsCompleted.Should().BeFalse();
    }

    [Fact]
    public async Task Given_Two_Waiting_The_Oldest_Goes_First()
    {
        // Arrange
        _limits.Change(LimitsOf(running: 1, waiting: 2));
        var running = await _slots.EnterAsync(Ct);
        var older = _slots.EnterAsync(Ct);
        var newer = _slots.EnterAsync(Ct);

        // Act
        running.Dispose();
        using var started = await older;

        // Assert
        newer.IsCompleted.Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Waiting_Request_Cancelled_It_Leaves_The_Queue_And_Holds_No_Slot()
    {
        // Arrange
        using var caller = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var running = await _slots.EnterAsync(Ct);
        var cancelled = _slots.EnterAsync(caller.Token);

        // Act
        await caller.CancelAsync();
        var next = _slots.EnterAsync(Ct);
        running.Dispose();
        using var started = await next;
        var exception = await Record.ExceptionAsync(() => cancelled);

        // Assert
        exception.Should().BeAssignableTo<OperationCanceledException>();
    }

    [Fact]
    public async Task Given_A_Raised_Limit_The_Next_Scrape_Starts_At_Once()
    {
        // Arrange
        using var running = await _slots.EnterAsync(Ct);

        // Act
        _limits.Change(LimitsOf(running: 2, waiting: 0));
        var next = _slots.EnterAsync(Ct);

        // Assert
        next.IsCompletedSuccessfully.Should().BeTrue();
    }

    [Fact]
    public async Task Given_Another_Limit_Changed_The_Slots_Stay_Taken()
    {
        // Arrange
        using var running = await _slots.EnterAsync(Ct);
        var limits = LimitsOf(running: 1, waiting: 1);
        limits.RequestsPerMinute = 5;

        // Act
        _limits.Change(limits);
        var next = _slots.EnterAsync(Ct);

        // Assert
        next.IsCompleted.Should().BeFalse();
    }

    [Fact]
    public async Task Given_Lowered_Limits_And_A_Full_Queue_No_Newcomer_Gets_In()
    {
        // Arrange
        _limits.Change(LimitsOf(running: 2, waiting: 2));
        using var first = await _slots.EnterAsync(Ct);
        using var second = await _slots.EnterAsync(Ct);
        var older = _slots.EnterAsync(Ct);
        var newer = _slots.EnterAsync(Ct);

        // Act
        _limits.Change(LimitsOf(running: 1, waiting: 1));
        var exception = await Record.ExceptionAsync(() => _slots.EnterAsync(Ct));

        // Assert
        exception.Assert.Refused(ErrorCode.RateLimited);
        older.IsCompleted.Should().BeFalse();
        newer.IsCompleted.Should().BeFalse();
    }

    // The newcomer is refused only while the waiting one still waits
    [Fact]
    public async Task Given_A_Lowered_Limit_A_Waiting_Scrape_Starts_Once_The_Running_Ones_Fit_It()
    {
        // Arrange
        _limits.Change(LimitsOf(running: 2, waiting: 1));
        var first = await _slots.EnterAsync(Ct);
        var second = await _slots.EnterAsync(Ct);
        var waiting = _slots.EnterAsync(Ct);
        _limits.Change(LimitsOf(running: 1, waiting: 1));

        // Act
        first.Dispose();
        var newcomer = _slots.EnterAsync(Ct);
        second.Dispose();
        using var started = await waiting.WaitAsync(Timeouts.Tracked, TimeProvider.System, Ct);
        var exception = await Record.ExceptionAsync(() => newcomer);

        // Assert
        exception.Assert.Refused(ErrorCode.RateLimited);
    }

    [Fact]
    public async Task Given_Raised_Limits_And_A_Full_Queue_The_Waiting_Start_Before_A_Newcomer()
    {
        // Arrange
        using var running = await _slots.EnterAsync(Ct);
        var waiting = _slots.EnterAsync(Ct);

        // Act
        _limits.Change(LimitsOf(running: 2, waiting: 2));
        var newcomer = _slots.EnterAsync(Ct);
        using var started = await waiting.WaitAsync(Timeouts.Tracked, TimeProvider.System, Ct);

        // Assert
        newcomer.IsCompleted.Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Waiting_Request_Cancelled_Its_Place_In_The_Queue_Is_Free()
    {
        // Arrange
        using var caller = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        using var running = await _slots.EnterAsync(Ct);
        var cancelled = _slots.EnterAsync(caller.Token);

        // Act
        await caller.CancelAsync();
        var next = _slots.EnterAsync(Ct);

        // Assert
        next.IsCompleted.Should().BeFalse();
    }

    [Fact]
    public async Task Given_Many_Scrapes_Cancelled_While_Others_End_No_Slot_Is_Lost()
    {
        // Arrange
        _limits.Change(LimitsOf(running: 3, waiting: 500));
        var callers = Enumerable
            .Range(0, 500)
            .Select(_ => CancellationTokenSource.CreateLinkedTokenSource(Ct))
            .ToList();

        // Act
        var scrapes = callers
            .Select(caller => Task.Run(() => ScrapeAsync(caller.Token), Ct))
            .ToList();
        var cancelling = callers
            .Where((_, index) => index % 2 == 0)
            .Select(caller => Task.Run(caller.Cancel, Ct))
            .ToList();
        await Task
            .WhenAll([.. scrapes, .. cancelling])
            .WaitAsync(Timeouts.Tracked, TimeProvider.System, Ct);
        var free = Enumerable
            .Range(0, 3)
            .Select(_ => _slots.EnterAsync(Ct))
            .ToList();

        // Assert
        free.Should().OnlyContain(slot => slot.IsCompletedSuccessfully);
        callers.ForEach(caller => caller.Dispose());
    }

    private async Task ScrapeAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var slot = await _slots.EnterAsync(cancellationToken);
            await Task.Yield();
        }
        catch (OperationCanceledException)
        {
            // Cancelled while waiting, which holds no slot
        }
    }

    private static LimitsOptions LimitsOf(int running, int waiting) =>
        new()
        {
            ConcurrentScrapes = running,
            QueuedScrapes = waiting
        };

    public void Dispose() => _slots.Dispose();
}
