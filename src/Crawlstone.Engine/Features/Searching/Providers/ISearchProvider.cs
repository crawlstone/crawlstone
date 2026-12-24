namespace Crawlstone.Engine.Features.Searching.Providers;

/// <summary>One search service. Nothing of its own leaves the adapter.</summary>
internal interface ISearchProvider
{
    SearchProviderKind Kind { get; }

    /// <summary>Whether it has what it needs, by the settings as they are now.</summary>
    bool IsConfigured { get; }

    IReadOnlySet<SearchSource> Sources { get; }

    /// <summary>One page of one source; a failure is a SearchProviderException.</summary>
    Task<ProviderResult> SearchAsync(ProviderQuery query, CancellationToken cancellationToken);
}
