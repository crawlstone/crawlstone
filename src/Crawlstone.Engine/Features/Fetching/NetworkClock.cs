namespace Crawlstone.Engine.Features.Fetching;

// Real time, apart from TimeProvider: sites and Chrome run on while a test holds that one still
internal sealed class NetworkClock(TimeProvider provider)
{
    public TimeProvider Provider { get; } = provider;

    public long Now => Provider.GetTimestamp();

    public TimeSpan Since(long timestamp) => Provider.GetElapsedTime(timestamp);
}
