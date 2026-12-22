namespace Flint.Features.Searching.Providers;

internal sealed record ProviderResult(IReadOnlyList<ProviderHit> Hits)
{
    // The provider answered, but some of what it asks itself did not
    public bool HasFailedEngines { get; init; }

    // Only a provider that was given the query's location and took it says so
    public bool SearchedAtLocation { get; init; }

    // What the provider could not do as asked, for the caller to read
    public IReadOnlyList<string> Warnings { get; init; } = [];
}
