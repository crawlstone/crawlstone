namespace Crawlstone.Engine.Features.Compat.Requests;

/// <summary>
/// The language most sites of a country are written in. Firecrawl's search has no field for one, and SearXNG searches a
/// country only together with a language.
/// </summary>
internal static class CountryLanguages
{
    // A variant only where the providers tell it apart from the plain language
    private const string OfOne =
        """
        am ET
        ar AE BH DZ EG IQ JO KW LB LY MA OM PS QA SA SD SY TN YE
        az AZ
        bg BG
        bn BD
        cs CZ
        da DK
        de AT DE LI
        el CY GR
        en AG AU BB BM BS BZ DM FJ GB GD GG GH GI GY IE IM JE JM KN KY LC LR NG NZ SL TT US VC VG VI ZM
        es AR BO CL CO CR CU DO EC ES GT HN MX NI PA PE PY SV UY VE
        et EE
        fa AF IR
        fo FO
        fr BF BJ CD CF CG CI FR GA GF GN GP MC ML MQ NC NE PF RE SN TG
        hr HR
        hu HU
        hy AM
        id ID
        is IS
        it IT SM VA
        ja JP
        ka GE
        km KH
        ko KR
        lo LA
        lt LT
        lv LV
        mn MN
        my MM
        nb NO
        ne NP
        nl NL SR
        pl PL
        pt AO CV MZ PT ST
        pt-BR BR
        ro MD RO
        ru BY RU
        si LK
        sk SK
        sl SI
        sq AL XK
        sr ME RS
        sv SE
        tg TJ
        th TH
        tr TR
        uk UA
        uz UZ
        vi VN
        zh CN
        zh-TW TW
        """;

    // Where a good part of the people or of the sites have another one
    private const string OfSeveral =
        """
        bs BA
        ca AD
        de CH
        en CA CM HK IN KE MT MU MY NA PH PK PR RW SG TZ UG ZA ZW
        fi FI
        fr DJ HT LU MG TD
        he IL
        mk MK
        nl BE
        ru KG KZ
        """;

    private static readonly Dictionary<string, string> Single = CountriesOf(OfOne);

    private static readonly Dictionary<string, string> Several = CountriesOf(OfSeveral);

    /// <summary>
    /// Null for a country Crawlstone knows no language of; `IsOneOfSeveral` when others would do as well.
    /// </summary>
    public static (string Language, bool IsOneOfSeveral)? Of(string country)
    {
        if (Single.TryGetValue(country, out var only)) return (only, false);
        if (Several.TryGetValue(country, out var first)) return (first, true);

        return null;
    }

    private static Dictionary<string, string> CountriesOf(string table) =>
        table
            .Split('\n', StringSplitOptions.TrimEntries)
            .Select(line => line.Split(' '))
            .SelectMany(words => words.Skip(1), (words, country) => (Country: country, Language: words[0]))
            .ToDictionary(entry => entry.Country, entry => entry.Language, StringComparer.OrdinalIgnoreCase);
}
