using Flint.Features.Settings;
using Microsoft.Extensions.Time.Testing;

namespace Flint.Tests.Features.Settings.Support;

// An instance's own clock, which says when its listener waits to connect again, so a test moves it no sooner
public sealed class ReconnectClock : FakeTimeProvider
{
    private readonly TaskCompletionSource _waiting = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task Waiting => _waiting.Task;

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = base.CreateTimer(callback, state, dueTime, period);
        if (dueTime == SettingsWatcher.ReconnectDelay) _waiting.TrySetResult();

        return timer;
    }
}
