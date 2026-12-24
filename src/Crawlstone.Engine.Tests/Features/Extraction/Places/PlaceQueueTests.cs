using Crawlstone.Engine.Features.Extraction.Places;

namespace Crawlstone.Engine.Tests.Features.Extraction.Places;

public class PlaceQueueTests : UnitTestBase
{
    private readonly PlaceQueue _queue = new(1);

    [Fact]
    public async Task Given_No_Free_Place_The_Longest_Waiting_Is_Next()
    {
        // Arrange
        var held = await _queue.EnterAsync(Ct);
        var first = _queue.EnterAsync(Ct);
        var second = _queue.EnterAsync(Ct);

        // Act
        held.Dispose();
        held.Dispose();
        await first.WaitAsync(Ct);

        // Assert
        _queue.Held.Should().Be(1);
        _queue.Waiting.Should().Be(1);
        second.IsCompleted.Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Wait_That_Is_Cancelled_The_Next_One_Gets_The_Place()
    {
        // Arrange
        using var leaving = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var held = await _queue.EnterAsync(Ct);
        var cancelled = _queue.EnterAsync(leaving.Token);
        var next = _queue.EnterAsync(Ct);

        // Act
        await leaving.CancelAsync();
        held.Dispose();

        // Assert
        (await next.WaitAsync(Ct)).Dispose();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cancelled);
        _queue.Held.Should().Be(0);
    }

    [Fact]
    public async Task Given_More_Places_Who_Waits_Gets_In_At_Once()
    {
        // Arrange
        using var held = await _queue.EnterAsync(Ct);
        var waiting = _queue.EnterAsync(Ct);

        // Act
        _queue.Resize(2);
        using var place = await waiting.WaitAsync(Ct);

        // Assert
        _queue.Held.Should().Be(2);
    }

    [Fact]
    public async Task Given_Fewer_Places_Who_Has_One_Keeps_It_And_The_Next_Waits_For_All_Too_Many()
    {
        // Arrange
        _queue.Resize(2);
        var first = await _queue.EnterAsync(Ct);
        var second = await _queue.EnterAsync(Ct);
        _queue.Resize(1);
        var waiting = _queue.EnterAsync(Ct);

        // Act
        first.Dispose();
        var isEarly = waiting.IsCompleted;
        second.Dispose();
        using var place = await waiting.WaitAsync(Ct);

        // Assert
        isEarly.Should().BeFalse();
        _queue.Held.Should().Be(1);
    }

    [Fact]
    public async Task Given_No_Free_Place_Only_Who_Must_Not_Wait_Gets_One_On_Top()
    {
        // Arrange
        var held = await _queue.EnterAsync(Ct);

        // Act
        var refused = _queue.TryEnter();
        var added = _queue.EnterAnyway();
        held.Dispose();
        var beside = _queue.TryEnter();
        added.Dispose();
        using var free = _queue.TryEnter();

        // Assert
        free.Should().NotBeNull();
        beside.Should().BeNull();
        refused.Should().BeNull();
    }

    [Fact]
    public async Task Given_Many_Who_Come_And_Leave_At_Once_No_Place_Is_Lost_Or_Held_Twice()
    {
        // Arrange
        const int places = 3;
        var most = 0;
        var held = 0;
        _queue.Resize(places);

        // Act
        await Task.WhenAll(Enumerable.Range(0, 2_000).Select(number => Task.Run(() => ComeAndLeaveAsync(number), Ct)));

        // Assert
        most.Should().BeLessThanOrEqualTo(places);
        _queue.Held.Should().Be(0);
        _queue.Waiting.Should().Be(0);

        async Task ComeAndLeaveAsync(int number)
        {
            using var leaving = new CancellationTokenSource();
            var entering = _queue.EnterAsync(leaving.Token);
            if (number % 3 == 0) await leaving.CancelAsync();

            try
            {
                using var place = await entering;
                InterlockedMax(ref most, Interlocked.Increment(ref held));
                await Task.Yield();
                Interlocked.Decrement(ref held);
            }
            catch (OperationCanceledException)
            {
            }
        }
    }

    private static void InterlockedMax(ref int most, int value)
    {
        int seen;

        do
        {
            seen = Volatile.Read(ref most);
        }
        while (value > seen && Interlocked.CompareExchange(ref most, value, seen) != seen);
    }
}
