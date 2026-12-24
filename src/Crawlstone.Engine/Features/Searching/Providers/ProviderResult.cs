namespace Crawlstone.Engine.Features.Searching.Providers;

internal sealed record ProviderResult(IReadOnlyList<ProviderHit> Hits)
{
    // The provider answered, but some of what it asks itself did not
    public bool HasFailedEngines { get; init; }

    // Only a provider that was given the query's location and took it says so
    public bool SearchedAtLocation { get; init; }

    // Why the country asked for did not count, as the first half of a sentence; null when it did or there was none
    public string? CountryProblem { get; init; }

    // What the provider could not do as asked, for the caller to read
    public IReadOnlyList<string> Warnings { get; init; } = [];
}
