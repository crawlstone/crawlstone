using System.Text.RegularExpressions;

namespace Crawlstone.Engine.Features.Scraping.Requests;

internal static partial class LocaleRules
{
    private const int MaxLanguages = 10;

    public static string? CountryProblemOf(string? country) =>
        IsCountry(country)
            ? null
            : "The country must be a two-letter code, such as `at`.";

    public static string? LanguagesProblemOf(IReadOnlyList<string> languages)
    {
        if (languages.Count > MaxLanguages) return $"There can be up to {MaxLanguages} languages.";

        return languages.All(IsLanguage)
            ? null
            : "A language must be a tag such as `de` or `de-AT`.";
    }

    public static bool IsCountry(string? country) => country is null || Country().IsMatch(country);

    public static bool IsLanguage(string? language) => language is not null && Language().IsMatch(language);

    [GeneratedRegex(@"^[a-z]{2}\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Country();

    [GeneratedRegex(@"^[a-z]{2,3}(-[a-z0-9]{1,8}){0,4}\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Language();
}
