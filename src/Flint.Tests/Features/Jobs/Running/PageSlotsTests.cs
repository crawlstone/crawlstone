using Flint.Features.Fetching;
using Flint.Features.Jobs;
using Flint.Features.Jobs.Running;
using Flint.Tests.Features.ApiKeys.Support;
using Microsoft.Extensions.Time.Testing;

namespace Flint.Tests.Features.Jobs.Running;

public sealed class PageSlotsTests : UnitTestBase, IDisposable
{
    private readonly OptionsMonitorStub<JobsOptions> _options = new(new JobsOptions { Workers = 1 });

    private readonly FakeTimeProvider _time = new();

    private readonly PageSlots _slots;

    public PageSlotsTests() => _slots = new PageSlots(_options, new NetworkClock(_time));

    [Fact]
    public async Task Given_No_Free_Worker_The_Longest_Waiting_Page_Is_Next()
    {
        // Arrange
        var running = await _slots.EnterAsync(Ct);
        var first = _slots.EnterAsync(Ct);
        var second = _slots.EnterAsync(Ct);

        // Act
        running.Dispose();
        running.Dispose();
        await first.WaitAsync(Ct);

        // Assert
        second.IsCompleted.Should().BeFalse();
    }

    [Fact]
    public async Task Given_More_Workers_In_The_Settings_A_Waiting_Page_Starts_At_Once()
    {
        // Arrange
        using var running = await _slots.EnterAsync(Ct);
        var waiting = _slots.EnterAsync(Ct);

        // Act
        _options.Change(new JobsOptions { Workers = 2 });

        // Assert
        using var slot = await waiting.WaitAsync(Ct);
        slot.Should().NotBeNull();
    }

    [Fact]
    public async Task Given_A_Waiting_Page_That_Is_Cancelled_It_Takes_No_Slot()
    {
        // Arrange
        using var leaving = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var running = await _slots.EnterAsync(Ct);
        var cancelled = _slots.EnterAsync(leaving.Token);
        var next = _slots.EnterAsync(Ct);

        // Act
        await leaving.CancelAsync();
        running.Dispose();

        // Assert
        await next.WaitAsync(Ct);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cancelled);
    }

    [Fact]
    public async Task Given_A_Page_That_Runs_Alone_It_Waits_For_The_Others_And_They_For_It()
    {
        // Arrange
        _options.Change(new JobsOptions { Workers = 4 });
        var running = await _slots.EnterAsync(Ct);

        // Act
        var alone = _slots.EnterAloneAsync(Ct);
        var next = _slots.EnterAsync(Ct);
        var isBeside = alone.IsCompleted;
        running.Dispose();
        var slot = await alone.WaitAsync(Ct);
        var isLetIn = next.IsCompleted;
        slot.Dispose();

        // Assert
        isBeside.Should().BeFalse();
        isLetIn.Should().BeFalse();
        await next.WaitAsync(Ct);
    }

    [Fact]
    public async Task Given_Two_Pages_That_Run_Alone_The_Others_Come_Between_Them()
    {
        // Arrange
        _options.Change(new JobsOptions { Workers = 4 });
        var first = await _slots.EnterAloneAsync(Ct);
        var second = _slots.EnterAloneAsync(Ct);
        var other = _slots.EnterAsync(Ct);

        // Act
        first.Dispose();
        var slot = await other.WaitAsync(Ct);
        var isBeside = second.IsCompleted;
        slot.Dispose();

        // Assert
        isBeside.Should().BeFalse();
        await second.WaitAsync(Ct);
    }

    [Fact]
    public async Task Given_A_Page_That_Hangs_While_It_Runs_Alone_The_Others_Go_On_After_A_While()
    {
        // Arrange
        _options.Change(new JobsOptions { Workers = 4 });
        using var hanging = await _slots.EnterAloneAsync(Ct);
        var suspect = _slots.EnterAloneAsync(Ct);
        var other = _slots.EnterAsync(Ct);

        // Act
        _time.Advance(PageSlots.LongestAlone - TimeSpan.FromSeconds(1));
        var isEarly = other.IsCompleted;
        _time.Advance(TimeSpan.FromSeconds(2));

        // Assert
        await other.WaitAsync(Ct);
        isEarly.Should().BeFalse();
        suspect.IsCompleted.Should().BeFalse();
    }

    [Fact]
    public async Task Given_Others_That_Do_Not_End_A_Page_That_Runs_Alone_Starts_Beside_Them_After_A_While()
    {
        // Arrange
        _options.Change(new JobsOptions { Workers = 2 });
        using var hanging = await _slots.EnterAsync(Ct);
        var alone = _slots.EnterAloneAsync(Ct);
        var next = _slots.EnterAsync(Ct);

        // Act
        _time.Advance(PageSlots.LongestAlone + TimeSpan.FromSeconds(1));
        var slot = await alone.WaitAsync(Ct);
        var isLetIn = next.IsCompleted;
        slot.Dispose();

        // Assert
        isLetIn.Should().BeFalse();
        await next.WaitAsync(Ct);
    }

    [Fact]
    public async Task Given_A_Page_That_Gives_Up_Before_It_Ran_Alone_The_Others_Go_On()
    {
        // Arrange
        _options.Change(new JobsOptions { Workers = 2 });
        using var leaving = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        using var running = await _slots.EnterAsync(Ct);
        var alone = _slots.EnterAloneAsync(leaving.Token);
        var other = _slots.EnterAsync(Ct);

        // Act
        await leaving.CancelAsync();
        await other.WaitAsync(Ct);
        running.Dispose();
        (await other).Dispose();

        // Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => alone);
        await _slots.EnterAloneAsync(Ct).WaitAsync(Ct);
    }

    public void Dispose() => _slots.Dispose();
}
