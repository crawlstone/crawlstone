using System.Collections.Concurrent;

namespace Crawlstone.Engine.Tests.Features.Extraction.Support;

// Real time, except that a pause between two tries is over at once and stands on record
internal sealed class EagerClock : TimeProvider
{
    private static readonly TimeSpan LongestPause = TimeSpan.FromSeconds(25);

    private readonly ConcurrentQueue<TimeSpan> _pauses = new();

    public IReadOnlyList<TimeSpan> Pauses => [.. _pauses];

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var isPause = dueTime > TimeSpan.Zero && dueTime < LongestPause;
        if (isPause) _pauses.Enqueue(dueTime);

        return base.CreateTimer(callback, state, isPause ? TimeSpan.Zero : dueTime, period);
    }
}
