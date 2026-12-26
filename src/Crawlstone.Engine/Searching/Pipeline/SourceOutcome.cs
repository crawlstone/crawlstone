using Crawlstone.Engine.Searching.Providers;

namespace Crawlstone.Engine.Searching.Pipeline;

// How one source of a search went; without a provider, none of them answered
internal sealed record SourceOutcome(SearchSource Source)
{
    public SearchProviderKind? Provider { get; init; }

    public IReadOnlyList<ProviderHit> Hits { get; init; } = [];

    // A sentence for each provider that was tried or rests, the provider's name first
    public IReadOnlyList<string> Failures { get; init; } = [];

    public IReadOnlyList<string> Warnings { get; init; } = [];
}
