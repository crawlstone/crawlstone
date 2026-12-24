using Crawlstone.Engine.Features.Proxies.Selection;

namespace Crawlstone.Engine.Features.Fetching;

/// <summary>Knows the proxies a page can be fetched through.</summary>
internal interface IEgressProxies
{
    /// <summary>What a request means under the settings, which decide for one that leaves it open.</summary>
    ProxyUse UseFor(ProxyUse asked);

    /// <summary>
    /// One for the site and country that is none of those tried for the page, or null. It promises nothing yet, and
    /// takes a request nobody has checked.
    /// </summary>
    Task<EgressProxy?> PickAsync(
        FetchRequest request, IReadOnlyList<EgressProxy> tried, CancellationToken cancellationToken);

    /// <summary>Counts a request through the proxy until it is disposed.</summary>
    IDisposable Enter(EgressProxy proxy);

    /// <summary>Tells what became of a request; `error` names neither an address nor a password.</summary>
    Task ReportAsync(
        EgressProxy proxy, Uri url, ProxyOutcome outcome, string? error, CancellationToken cancellationToken);
}
