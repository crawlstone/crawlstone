using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Proxies.Selection;

namespace Crawlstone.Engine.Fetch;

// Knows the proxies a page can be fetched through
internal interface IEgressProxies
{
    // What a request means under the settings, which decide for one that leaves it open
    ProxyUse UseFor(ProxyUse asked);

    // An untried proxy for the site and country, or null; it promises nothing and takes an unchecked request
    Task<EgressProxy?> PickAsync(
        FetchRequest request, IReadOnlyList<EgressProxy> tried, CancellationToken cancellationToken);

    // Counts a request through the proxy until it is disposed
    IDisposable Enter(EgressProxy proxy);

    // Tells what became of a request; `error` names neither an address nor a password
    Task ReportAsync(
        EgressProxy proxy, Uri url, ProxyOutcome outcome, string? error, CancellationToken cancellationToken);
}
