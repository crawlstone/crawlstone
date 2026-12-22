using System.Globalization;

namespace Flint.Features.Compat.Requests;

/// <summary>
/// The country of a `location` such as `Vienna,Austria` or `Wien, Österreich`: Flint's providers take a country and no
/// place.
/// </summary>
internal static class CompatPlaces
{
    private static readonly Lazy<Dictionary<string, string>> Countries = new(NamesOfCountries);

    public static string? CountryOf(string location)
    {
        var last = location.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .LastOrDefault();
        if (last is null) return null;

        if (Countries.Value.TryGetValue(last, out var code)) return code;

        // `San Francisco, CA` is a state, not Canada: a code counts only when it is all that was sent
        var whole = location.Trim();

        return whole.Length == 2 && Countries.Value.ContainsValue(whole.ToUpperInvariant())
            ? whole.ToUpperInvariant()
            : null;
    }

    // In English and in each language of the country, as `Schweiz` and `Suisse`
    private static Dictionary<string, string> NamesOfCountries()
    {
        var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var regions = CultureInfo
            .GetCultures(CultureTypes.SpecificCultures)
            .Select(culture => new RegionInfo(culture.Name))
            .Where(region => region.TwoLetterISORegionName.Length == 2)
            .ToList();

        foreach (var region in regions) names[region.EnglishName] = region.TwoLetterISORegionName;

        // A name that two countries share says neither, unless it is the English one of the first
        var local = regions
            .GroupBy(region => region.NativeName, region => region.TwoLetterISORegionName)
            .Where(countries => countries.Distinct().Count() == 1);

        foreach (var countries in local) names.TryAdd(countries.Key, countries.First());

        return names;
    }
}
