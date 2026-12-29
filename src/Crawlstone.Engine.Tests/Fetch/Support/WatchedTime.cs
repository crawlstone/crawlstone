using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Fetch.Support;

// Moves only as a test says, and tells when somebody begins to wait on it
internal sealed class WatchedTime : FakeTimeProvider
{
    private volatile TaskCompletionSource _begun = new(TaskCreationOptions.RunContinuationsAsynchronously);

    // Completes with the next timer that is made
    public Task WaitBeginsAsync()
    {
        _begun = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        return _begun.Task;
    }

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = base.CreateTimer(callback, state, dueTime, period);
        _begun.TrySetResult();

        return timer;
    }
}
