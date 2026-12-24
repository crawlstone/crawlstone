namespace Crawlstone.Engine.Features.Fetching;

/// <summary>
/// The clock of deadlines, gaps and idle limits. It is apart from the injected `TimeProvider`, because sites and
/// Chrome run on real time while a test holds that one still.
/// </summary>
internal sealed class NetworkClock(TimeProvider provider)
{
    public TimeProvider Provider { get; } = provider;

    public long Now => Provider.GetTimestamp();

    public TimeSpan Since(long timestamp) => Provider.GetElapsedTime(timestamp);
}
