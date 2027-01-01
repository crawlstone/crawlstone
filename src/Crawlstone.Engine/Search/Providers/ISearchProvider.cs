using Crawlstone.Engine.Search.Options;
using Crawlstone.Engine.Search.Requests;

namespace Crawlstone.Engine.Search.Providers;

// Nothing of a provider's own leaves its adapter
internal interface ISearchProvider
{
    SearchProviderKind Kind { get; }

    // Whether each call costs its owner money
    bool IsPaid { get; }

    // Whether it has what it needs, by the settings as they are now
    bool IsConfigured { get; }

    IReadOnlySet<SearchSource> Sources { get; }

    // Whether it can be asked for that page at all
    bool HasPage(ProviderQuery query) => true;

    // One page of one source; a failure is a SearchProviderException
    Task<ProviderResult> SearchAsync(ProviderQuery query, CancellationToken cancellationToken);
}
