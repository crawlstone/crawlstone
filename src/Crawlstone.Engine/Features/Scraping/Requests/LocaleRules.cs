using System.Text.RegularExpressions;

namespace Crawlstone.Engine.Features.Scraping.Requests;

internal static partial class LocaleRules
{
    public static bool IsCountry(string? country) => country is null || Country().IsMatch(country);

    public static bool IsLanguage(string? language) => language is not null && Language().IsMatch(language);

    [GeneratedRegex(@"^[a-z]{2}\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Country();

    [GeneratedRegex(@"^[a-z]{2,3}(-[a-z0-9]{1,8}){0,4}\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Language();
}
