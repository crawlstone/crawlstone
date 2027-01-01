using Crawlstone.Engine.Search.Providers;

namespace Crawlstone.Engine.Search.Pipeline;

// What one search may still ask of providers that bill each call; its sources share it and run side by side
internal sealed class PaidCalls(int most)
{
    private int _left = most;

    public bool TryTake(ISearchProvider provider) => !provider.IsPaid || Interlocked.Decrement(ref _left) >= 0;
}
