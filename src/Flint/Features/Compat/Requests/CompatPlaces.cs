using System.Globalization;

namespace Flint.Features.Compat.Requests;

/// <summary>
/// The country of a `location` such as `Vienna,Austria`: Flint's providers take a country and no place.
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

        return last.Length == 2 && Countries.Value.ContainsValue(last.ToUpperInvariant())
            ? last.ToUpperInvariant()
            : null;
    }

    private static Dictionary<string, string> NamesOfCountries()
    {
        var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var regions = CultureInfo
            .GetCultures(CultureTypes.SpecificCultures)
            .Select(culture => new RegionInfo(culture.Name))
            .Where(region => region.TwoLetterISORegionName.Length == 2);

        foreach (var region in regions) names[region.EnglishName] = region.TwoLetterISORegionName;

        return names;
    }
}
