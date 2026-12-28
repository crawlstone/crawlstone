using Crawlstone.Engine.Content.Options;
using Crawlstone.Engine.Content.Pipeline;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.Content.Support;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Content.Pipeline;

public sealed class ReadingPlacesTests : UnitTestBase, IDisposable
{
    private static readonly TimeSpan TimeLimit = TimeSpan.FromSeconds(30);

    private readonly FakeTimeProvider _time = new();

    private readonly ContentLimitsStub _limits = new();

    // Holds the work of a library that takes no token
    private readonly ManualResetEventSlim _library = new();

    private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly ReadingPlaces _places;

    public ReadingPlacesTests()
    {
        _limits.CurrentValue.ParallelDocuments = 1;
        _places = new ReadingPlaces(_limits, _time, NullLogger.Instance);
    }

    [Fact]
    public async Task Given_No_Free_Place_The_Work_Waits()
    {
        // Arrange
        var running = RunAsync(Stuck, Ct);
        await _started.Task.WaitAsync(Ct);

        // Act
        var waiting = RunAsync(_ => "read", Ct);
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
        var running = RunAsync(Stuck, Ct);
        await _started.Task.WaitAsync(Ct);

        // Act
        _time.Advance(TimeLimit);
        var thrown = await Record.ExceptionAsync(() => running.WaitAsync(Ct));

        // Assert
        thrown.Should().BeOfType<CrawlstoneException>();
        ((CrawlstoneException)thrown!).Error.Code.Should().Be(ErrorCode.Timeout);
    }

    // What a library goes on with takes its memory, so the next page waits for its end
    [Fact]
    public async Task Given_A_Library_That_Ignores_Its_Token_It_Keeps_The_Place_Until_It_Ends()
    {
        // Arrange
        var running = RunAsync(Stuck, Ct);
        await _started.Task.WaitAsync(Ct);
        var waiting = RunAsync(token => token.IsCancellationRequested ? "late" : "read", Ct);

        // Act
        _time.Advance(TimeLimit);
        await Record.ExceptionAsync(() => running);
        var isWaiting = !waiting.IsCompleted;
        _library.Set();
        var read = await waiting.WaitAsync(Ct);

        // Assert
        isWaiting.Should().BeTrue();
        read.Should().Be("read");
    }

    [Fact]
    public async Task Given_A_Raised_Limit_A_Waiting_Page_Is_Read_At_Once()
    {
        // Arrange
        _ = RunAsync(Stuck, Ct);
        await _started.Task.WaitAsync(Ct);
        var waiting = RunAsync(_ => "read", Ct);

        // Act
        _limits.Change(new ContentLimitsOptions { ParallelDocuments = 2 });
        var read = await waiting.WaitAsync(Ct);

        // Assert
        read.Should().Be("read");
        _library.IsSet.Should().BeFalse();
    }

    [Fact]
    public async Task Given_Work_That_Fails_Its_Place_Is_Free_Again()
    {
        // Act
        var thrown = await Record.ExceptionAsync(() => RunAsync<string>(_ => throw new FormatException(), Ct));
        var read = await RunAsync(_ => "read", Ct);

        // Assert
        thrown.Should().BeOfType<FormatException>();
        read.Should().Be("read");
    }

    [Fact]
    public async Task Given_A_Caller_Who_Leaves_While_Waiting_The_Work_Never_Starts()
    {
        // Arrange
        using var caller = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var running = RunAsync(Stuck, Ct);
        await _started.Task.WaitAsync(Ct);
        var hasStarted = false;
        var waiting = RunAsync(_ => hasStarted = true, caller.Token);

        // Act
        await caller.CancelAsync();
        var thrown = await Record.ExceptionAsync(() => waiting);
        _library.Set();
        await running;

        // Assert
        thrown.Should().BeAssignableTo<OperationCanceledException>();
        hasStarted.Should().BeFalse();
    }

    private Task<T> RunAsync<T>(Func<CancellationToken, T> read, CancellationToken cancellationToken) =>
        _places.RunAsync(token => Task.FromResult(read(token)), TimeLimit, cancellationToken);

    private string Stuck(CancellationToken cancellationToken)
    {
        _started.TrySetResult();
        _library.Wait(CancellationToken.None);

        return "done";
    }

    public void Dispose()
    {
        _library.Set();
        _places.Dispose();
    }
}
