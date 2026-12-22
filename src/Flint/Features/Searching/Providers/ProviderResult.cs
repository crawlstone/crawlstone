namespace Flint.Features.Searching.Providers;

internal sealed record ProviderResult(IReadOnlyList<ProviderHit> Hits)
{
    // The provider answered, but some of what it asks itself did not
    public bool HasFailedEngines { get; init; }

    // What the provider could not do as asked, for the caller to read
    public IReadOnlyList<string> Warnings { get; init; } = [];
}
