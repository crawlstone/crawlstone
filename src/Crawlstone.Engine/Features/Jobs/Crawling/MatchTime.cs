using Crawlstone.Engine.Features.Fetching;

namespace Crawlstone.Engine.Features.Jobs.Crawling;

/// <summary>
/// How long the path patterns of a crawl may take for the addresses of one page together. More addresses may take
/// longer, so that it is always the patterns that are too slow and never the page that is too large.
/// </summary>
internal sealed class MatchTime(NetworkClock clock)
{
    private static readonly TimeSpan Start = TimeSpan.FromSeconds(5);

    // Far more than a hundred harmless patterns take, on a busy machine too
    private static readonly TimeSpan PerAddress = TimeSpan.FromMilliseconds(1);

    private TimeSpan _left = Start;

    public bool IsOver => _left < TimeSpan.Zero;

    public long Now => clock.Now;

    public void AddAddress() => _left += PerAddress;

    public void SpendSince(long start) => _left -= clock.Since(start);
}
