namespace Crawlstone.Engine.Search.Providers;

internal sealed record ProviderResult(IReadOnlyList<ProviderHit> Hits)
{
    // The provider answered, but some of what it asks itself did not
    public bool HasFailedEngines { get; init; }

    // Those that failed are few or never answer, so a search without a hit found nothing
    public bool DoMostEnginesAnswer { get; init; }

    // Only a provider that was given the query's location and took it says so
    public bool SearchedAtLocation { get; init; }

    // Why the country asked for did not count, as the first half of a sentence; null when it did or there was none
    public string? CountryProblem { get; init; }

    // What the provider could not do as asked, for the caller to read
    public IReadOnlyList<string> Warnings { get; init; } = [];
}
