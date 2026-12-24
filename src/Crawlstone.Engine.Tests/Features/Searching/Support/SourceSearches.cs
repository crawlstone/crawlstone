using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Searching;
using Crawlstone.Engine.Features.Searching.Pipeline;
using Crawlstone.Engine.Tests.Features.ApiKeys.Support;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Features.Searching.Support;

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
        SearchRequest request, CancellationToken cancellationToken, SearchSource source = SearchSource.Web)
    {
        var clock = new NetworkClock(TimeProvider.System);
        var sources = new SourceSearch(
            [SearXng, Brave, Serper], Options, _cooldowns, clock, NullLogger<SourceSearch>.Instance);

        using var deadline = new Deadline(
            TimeSpan.FromMilliseconds(request.TimeoutMs), clock, cancellationToken);

        return await sources.SearchAsync(request, source, deadline);
    }

    public void Dispose() => _cooldowns.Dispose();
}
