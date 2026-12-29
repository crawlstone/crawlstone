using System.Collections.Concurrent;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Tests.Components.Jobs.Support;

// Remembers how long each timer was set for, so a test finds one that a page left behind
public sealed class TimerRecorder(DateTimeOffset start) : FakeTimeProvider(start)
{
    private readonly ConcurrentQueue<TimeSpan> _waits = [];

    public IReadOnlyCollection<TimeSpan> Waits => _waits;

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        _waits.Enqueue(dueTime);
        return base.CreateTimer(callback, state, dueTime, period);
    }
}
