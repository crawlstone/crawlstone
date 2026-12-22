using Flint.Features.Content;
using Flint.Infrastructure.Errors;
using Microsoft.Extensions.Time.Testing;

namespace Flint.Tests.Features.Content;

public sealed class ReadingPlacesTests : UnitTestBase, IDisposable
{
    private readonly FakeTimeProvider _time = new();

    // Holds the work of a library that takes no token
    private readonly ManualResetEventSlim _library = new();

    private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly ReadingPlaces _places;

    public ReadingPlacesTests() => _places = new ReadingPlaces(places: 1, _time);

    [Fact]
    public async Task Given_No_Free_Place_The_Work_Waits()
    {
        // Arrange
        var running = _places.RunAsync(Stuck, Ct);
        await _started.Task.WaitAsync(Ct);

        // Act
        var waiting = _places.RunAsync(_ => "read", Ct);
        var isWaiting = !waiting.IsCompleted;
        _library.Set();
        await running;
        var read = await waiting;

        // Assert
        isWaiting.Should().BeTrue();
        read.Should().Be("read");
    }

    [Fact]
    public async Task Given_A_Library_That_Ignores_Its_Token_The_Read_Ends_In_Time()
    {
        // Arrange
        var running = _places.RunAsync(Stuck, Ct);
        await _started.Task.WaitAsync(Ct);

        // Act
        _time.Advance(ReadingPlaces.TimeLimit);
        var thrown = await Record.ExceptionAsync(() => running.WaitAsync(Ct));

        // Assert
        thrown.Should().BeOfType<FlintException>();
        ((FlintException)thrown!).Error.Code.Should().Be(ErrorCode.Timeout);
    }

    // The time of the waiting page has not begun when the one before it is out of its own
    [Fact]
    public async Task Given_A_Library_That_Ignores_Its_Token_The_Next_Page_Takes_The_Place()
    {
        // Arrange
        var running = _places.RunAsync(Stuck, Ct);
        await _started.Task.WaitAsync(Ct);
        var waiting = _places.RunAsync(token => token.IsCancellationRequested ? "late" : "read", Ct);

        // Act
        _time.Advance(ReadingPlaces.TimeLimit);
        await Record.ExceptionAsync(() => running);
        var read = await waiting.WaitAsync(Ct);

        // Assert
        read.Should().Be("read");
        _library.IsSet.Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Caller_Who_Leaves_While_Waiting_The_Work_Never_Starts()
    {
        // Arrange
        using var caller = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var running = _places.RunAsync(Stuck, Ct);
        await _started.Task.WaitAsync(Ct);
        var hasStarted = false;
        var waiting = _places.RunAsync(_ => hasStarted = true, caller.Token);

        // Act
        await caller.CancelAsync();
        var thrown = await Record.ExceptionAsync(() => waiting);
        _library.Set();
        await running;

        // Assert
        thrown.Should().BeAssignableTo<OperationCanceledException>();
        hasStarted.Should().BeFalse();
    }

    private string Stuck(CancellationToken cancellationToken)
    {
        _started.TrySetResult();
        _library.Wait(CancellationToken.None);

        return "done";
    }

    public void Dispose() => _library.Set();
}
