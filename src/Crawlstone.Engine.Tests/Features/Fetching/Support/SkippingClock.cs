namespace Crawlstone.Engine.Tests.Features.Fetching.Support;

// Real timers, and as much time gone by at once as a test says
internal sealed class SkippingClock : TimeProvider
{
    private long _skipped;

    public override long GetTimestamp() => System.GetTimestamp() + Interlocked.Read(ref _skipped);

    public void Skip(TimeSpan time) =>
        Interlocked.Add(ref _skipped, (long)(time.TotalSeconds * TimestampFrequency));
}
