using Crawlstone.Features.Playground.Runs;
using Crawlstone.Tests.Features.Playground.Support;
using Microsoft.Extensions.Logging.Abstractions;

namespace Crawlstone.Tests.Features.Playground.Runs;

// Over work that doesn't listen to its token, as a scrape near its end
public class PlaygroundRunTests : UnitTestBase
{
    private readonly TaskCompletionSource<string> _first = new();

    private readonly TaskCompletionSource<string> _second = new();

    private PlaygroundTestData Playground => Data.Of<PlaygroundTestData>();

    private static PlaygroundRun<string> NewRun() =>
        new(action =>
        {
            action();
            return Task.CompletedTask;
        }, () => { }, TimeProvider.System, NullLogger.Instance);

    [Fact]
    public async Task Given_An_Answer_After_Cancel_The_Run_Stays_Cancelled()
    {
        // Arrange
        using var run = NewRun();
        var started = run.StartAsync((_, _) => _first.Task);
        run.Cancel();

        // Act
        _first.SetResult(Playground.Text);
        await started;

        // Assert
        run.IsCancelled.Should().BeTrue();
        run.Result.Should().BeNull();
    }

    [Fact]
    public async Task Given_Work_That_Does_Not_Stop_The_Run_Ends_With_The_Cancel()
    {
        // Arrange
        using var run = NewRun();
        var started = run.StartAsync((_, _) => _first.Task);

        // Act
        run.Cancel();
        await started.WaitAsync(Timeouts.Render, TimeProvider.System, Ct);

        // Assert
        run.IsCancelled.Should().BeTrue();
    }

    [Fact]
    public async Task Given_An_Old_Answer_While_A_Newer_Run_Is_Under_Way_It_Is_Left_Out()
    {
        // Arrange
        using var run = NewRun();
        var first = run.StartAsync((_, _) => _first.Task);
        run.Cancel();
        var second = run.StartAsync((_, _) => _second.Task);

        // Act
        _first.SetResult(Playground.Text);
        await first;
        var isRunning = run.IsRunning;
        _second.SetResult(Playground.Title);
        await second;

        // Assert
        isRunning.Should().BeTrue();
        run.Result.Should().Be(Playground.Title);
    }

    [Fact]
    public async Task Given_An_Old_Failure_After_Cancel_It_Is_Left_Out()
    {
        // Arrange
        using var run = NewRun();
        var started = run.StartAsync((_, _) => _first.Task);
        run.Cancel();

        // Act
        _first.SetException(new InvalidOperationException(Playground.Text));
        await started;

        // Assert
        run.Failure.Should().BeNull();
        run.IsCancelled.Should().BeTrue();
    }
}
