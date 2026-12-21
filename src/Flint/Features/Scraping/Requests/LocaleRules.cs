using System.Text.RegularExpressions;

namespace Flint.Features.Scraping.Requests;

internal static partial class LocaleRules
{
    private const int MaxLanguages = 10;

    public static string? CountryProblemOf(string? country) =>
        country is not null && !Country().IsMatch(country)
            ? "The country must be a two-letter code, such as `at`."
            : null;

    public static string? LanguagesProblemOf(IReadOnlyList<string> languages)
    {
        if (languages.Count > MaxLanguages) return $"There can be up to {MaxLanguages} languages.";

        return languages.All(language => language is not null && Language().IsMatch(language))
            ? null
            : "A language must be a tag such as `de` or `de-AT`.";
    }

    [GeneratedRegex(@"^[a-z]{2}\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Country();

    [GeneratedRegex(@"^[a-z]{2,3}(-[a-z0-9]{1,8}){0,4}\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Language();
}
