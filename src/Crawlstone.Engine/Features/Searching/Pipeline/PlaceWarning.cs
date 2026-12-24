using Crawlstone.Engine.Features.Searching.Providers;

namespace Crawlstone.Engine.Features.Searching.Pipeline;

/// <summary>The one sentence on what a provider did with the place and the country it was asked for.</summary>
internal static class PlaceWarning
{
    public static string? Of(SearchProviderKind provider, ProviderQuery query, ProviderResult result)
    {
        var name = ProviderNames.Of(provider);
        var isPlaceLost = query.Location is not null && !result.SearchedAtLocation;

        return (isPlaceLost, result.CountryProblem) switch
        {
            (false, null) => null,
            (false, { } problem) => $"{problem}, so `country` had no effect.",
            (true, { } problem) => $"{problem}, so neither `location` nor `country` had an effect.",
            (true, null) when query.Country is null =>
                $"{name} searched without this `location`, and Crawlstone knows no country for it.",
            (true, null) =>
                $"{name} searched by country alone, so of `location` and `country` just `{query.Country}` counted."
        };
    }
}
