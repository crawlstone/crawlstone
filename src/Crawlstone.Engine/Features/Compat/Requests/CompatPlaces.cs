using System.Globalization;

namespace Crawlstone.Engine.Features.Compat.Requests;

// Takes the country of a <c>location</c> such as <c>Vienna,Austria</c>: most providers take no place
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

        foreach (var region in regions) names.TryAdd(region.NativeName, region.TwoLetterISORegionName);

        return names;
    }
}
