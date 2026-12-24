namespace Crawlstone.Engine.Features.Searching.Providers;

/// <summary>The countries and languages Brave's API reference lists; it refuses a request with any other.</summary>
internal static class BraveLocales
{
    private static readonly HashSet<string> Countries = new(
        ("AR AU AT BE BR CA CL DK FI FR DE GR HK IN ID IT JP KR MY MX NL NZ NO CN PL PT PH RU SA ZA ES SE CH TW TR "
         + "GB US").Split(' '),
        StringComparer.OrdinalIgnoreCase);

    private static readonly HashSet<string> Languages = new(
        ("ar eu bn bg ca zh-hans zh-hant hr cs da nl en en-gb et fi fr gl de el gu he hi hu is it ja jp kn ko lv lt "
         + "ms ml mr nb pl pt-br pt-pt pa ro ru sr sk sl es sv ta te th tr uk vi").Split(' '),
        StringComparer.OrdinalIgnoreCase);

    public static string? CountryOf(string? country) =>
        country is not null && Countries.Contains(country)
            ? country.ToUpperInvariant()
            : null;

    // `de-AT` is `de` to Brave, `pt-BR` stays, and Chinese and Portuguese need to say which
    public static string? LanguageOf(string? language)
    {
        if (language is null) return null;

        var tag = language.ToLowerInvariant();
        if (Languages.Contains(tag)) return tag;

        var primary = tag.Split('-')[0];
        var variant = primary switch
        {
            "zh" when tag is "zh-tw" or "zh-hk" or "zh-mo" => "zh-hant",
            "zh" => "zh-hans",
            "pt" => "pt-pt",
            _ => primary
        };

        return Languages.Contains(variant)
            ? variant
            : null;
    }
}
