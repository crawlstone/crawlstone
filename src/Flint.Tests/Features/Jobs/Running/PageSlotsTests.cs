using Flint.Features.Jobs;
using Flint.Features.Jobs.Running;
using Flint.Tests.Features.ApiKeys.Support;

namespace Flint.Tests.Features.Jobs.Running;

public sealed class PageSlotsTests : UnitTestBase, IDisposable
{
    private readonly OptionsMonitorStub<JobsOptions> _options = new(new JobsOptions { Workers = 1 });

    private readonly PageSlots _slots;

    public PageSlotsTests() => _slots = new PageSlots(_options);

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

    public void Dispose() => _slots.Dispose();
}
