namespace Flint.Features.Fetching;

/// <summary>Until proxies can be entered.</summary>
internal sealed class NoProxies : IEgressProxies
{
    public Task<EgressProxy?> PickAsync(
        FetchRequest request, IReadOnlyList<EgressProxy> tried, CancellationToken cancellationToken) =>
        Task.FromResult<EgressProxy?>(null);
}
