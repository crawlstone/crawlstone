namespace Crawlstone.Engine.Features.Searching.Providers;

// Nothing of a provider's own leaves its adapter
internal interface ISearchProvider
{
    SearchProviderKind Kind { get; }

    // Whether it has what it needs, by the settings as they are now
    bool IsConfigured { get; }

    IReadOnlySet<SearchSource> Sources { get; }

    // One page of one source; a failure is a SearchProviderException
    Task<ProviderResult> SearchAsync(ProviderQuery query, CancellationToken cancellationToken);
}
