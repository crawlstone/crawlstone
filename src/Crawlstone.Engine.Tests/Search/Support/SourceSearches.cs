using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Search.Options;
using Crawlstone.Engine.Search.Pipeline;
using Crawlstone.Engine.Search.Requests;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Search.Support;

// The search of one source over three fake providers, with a clock of its own for the rests
internal sealed class SourceSearches : IDisposable
{
    private readonly ProviderCooldowns _cooldowns;

    public SourceSearches() => _cooldowns = new(Options, Clock);

    public FakeProvider SearXng { get; } = new(SearchProviderKind.SearXng);

    public FakeProvider Brave { get; } = new(SearchProviderKind.Brave);

    public FakeProvider Serper { get; } = new(SearchProviderKind.Serper);

    public OptionsMonitorStub<SearchOptions> Options { get; } = new(new());

    public FakeTimeProvider Clock { get; } = new();

    public async Task<SourceOutcome> SearchAsync(
        SearchRequest request, CancellationToken cancellationToken, SearchSource source = SearchSource.Web,
        PaidCalls? paidCalls = null)
    {
        var clock = new NetworkClock(TimeProvider.System);
        var sources = new SourceSearch(
            [SearXng, Brave, Serper], Options, _cooldowns, clock, NullLogger<SourceSearch>.Instance);

        using var deadline = new Deadline(
            TimeSpan.FromMilliseconds(request.TimeoutMs), clock, cancellationToken);

        var limits = new SearchLimits(deadline, paidCalls ?? new(Options.CurrentValue.MaxPaidCalls));

        return await sources.SearchAsync(request, source, limits);
    }

    public void Dispose() => _cooldowns.Dispose();
}
