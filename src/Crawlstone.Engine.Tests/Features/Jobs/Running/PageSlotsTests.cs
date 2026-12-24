using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Jobs;
using Crawlstone.Engine.Features.Jobs.Running;
using Crawlstone.Engine.Tests.Features.ApiKeys.Support;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Features.Jobs.Running;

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
        _slots.Running.Should().Be(1);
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
        var alone = EnterAloneAsync(Ct);
        var next = _slots.EnterAsync(Ct);
        var besideOther = _slots.Running;
        running.Dispose();
        var slot = await alone.WaitAsync(Ct);
        var besideAlone = _slots.Running;
        slot.Dispose();

        // Assert
        besideOther.Should().Be(1);
        besideAlone.Should().Be(1);
        await next.WaitAsync(Ct);
    }

    [Fact]
    public async Task Given_Two_Pages_That_Run_Alone_The_Others_Come_Between_Them()
    {
        // Arrange
        _options.Change(new JobsOptions { Workers = 4 });
        var first = await EnterAloneAsync(Ct);
        var second = EnterAloneAsync(Ct);
        var other = _slots.EnterAsync(Ct);

        // Act
        first.Dispose();
        var slot = await other.WaitAsync(Ct);
        var besideOther = _slots.Running;
        slot.Dispose();

        // Assert
        besideOther.Should().Be(1);
        await second.WaitAsync(Ct);
    }

    [Fact]
    public async Task Given_A_Page_That_Hangs_While_It_Runs_Alone_The_Others_Go_On_After_A_While()
    {
        // Arrange
        _options.Change(new JobsOptions { Workers = 4 });
        using var hanging = await EnterAloneAsync(Ct);
        var suspect = EnterAloneAsync(Ct);
        var other = _slots.EnterAsync(Ct);

        // Act
        _time.Advance(PageSlots.LongestAlone - TimeSpan.FromSeconds(1));
        var early = _slots.Running;
        _time.Advance(TimeSpan.FromSeconds(2));

        // Assert
        await other.WaitAsync(Ct);
        early.Should().Be(1);
        suspect.IsCompleted.Should().BeFalse();
        _slots.Running.Should().Be(2);
    }

    [Fact]
    public async Task Given_Others_That_Do_Not_End_A_Page_That_Runs_Alone_Starts_Beside_Them_After_A_While()
    {
        // Arrange
        _options.Change(new JobsOptions { Workers = 2 });
        using var hanging = await _slots.EnterAsync(Ct);
        var alone = EnterAloneAsync(Ct);
        var next = _slots.EnterAsync(Ct);

        // Act
        _time.Advance(PageSlots.LongestAlone + TimeSpan.FromSeconds(1));
        var slot = await alone.WaitAsync(Ct);
        var besideAlone = _slots.Running;
        slot.Dispose();

        // Assert
        besideAlone.Should().Be(2);
        await next.WaitAsync(Ct);
    }

    [Fact]
    public async Task Given_A_Page_That_Gives_Up_Before_It_Ran_Alone_The_Others_Go_On()
    {
        // Arrange
        _options.Change(new JobsOptions { Workers = 2 });
        using var leaving = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        using var running = await _slots.EnterAsync(Ct);
        var alone = EnterAloneAsync(leaving.Token);
        var other = _slots.EnterAsync(Ct);

        // Act
        var besideOther = _slots.Running;
        await leaving.CancelAsync();

        // Assert
        besideOther.Should().Be(1);
        (await other.WaitAsync(Ct)).Dispose();
        running.Dispose();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => alone);
        await EnterAloneAsync(Ct).WaitAsync(Ct);
    }

    // As a visit does, which gives back both in the end
    private async Task<IDisposable> EnterAloneAsync(CancellationToken cancellationToken)
    {
        var reservation = await _slots.ReserveAloneAsync(cancellationToken);

        try
        {
            var slot = await _slots.EnterAloneAsync(cancellationToken);
            return new Both(slot, reservation);
        }
        catch
        {
            reservation.Dispose();
            throw;
        }
    }

    public void Dispose() => _slots.Dispose();

    private sealed class Both(IDisposable slot, IDisposable reservation) : IDisposable
    {
        public void Dispose()
        {
            slot.Dispose();
            reservation.Dispose();
        }
    }
}
