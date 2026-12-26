using Crawlstone.Engine.Features.Fetching;

namespace Crawlstone.Engine.Features.Jobs.Crawling;

// The patterns' time limit grows with the addresses, so only slow patterns run out, never a large page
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
