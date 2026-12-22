namespace Flint.Features.Fetching;

/// <summary>Knows the proxies a page can be fetched through.</summary>
internal interface IEgressProxies
{
    /// <summary>One for the site and country that is none of those tried for the page, or null.</summary>
    Task<EgressProxy?> PickAsync(
        FetchRequest request, IReadOnlyList<EgressProxy> tried, CancellationToken cancellationToken);
}
