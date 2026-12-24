namespace Crawlstone.Engine.Tests.Features.Fetching.Support;

// Real timers, and a while gone by with each look at the time, as on a busy machine
internal sealed class HurriedClock(TimeSpan gone) : TimeProvider
{
    private int _looks;

    public override long GetTimestamp() =>
        System.GetTimestamp() + (long)(Interlocked.Increment(ref _looks) * gone.TotalSeconds * TimestampFrequency);
}
