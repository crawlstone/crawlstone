using Flint.Features.ApiKeys;
using Flint.Infrastructure.Errors;
using Flint.Tests.Features.ApiKeys.Support;

namespace Flint.Tests.Features.ApiKeys;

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

    private static LimitsOptions LimitsOf(int running, int waiting) =>
        new()
        {
            ConcurrentScrapes = running,
            QueuedScrapes = waiting
        };

    public void Dispose() => _slots.Dispose();
}
