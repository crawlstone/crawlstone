using System.Text.RegularExpressions;

namespace Crawlstone.Engine.Features.Fetching.Judging;

/// <summary>
/// Finds what a server left for the script to write on a page that otherwise looks whole. A page that is all there
/// brings its data too, but shows it, so only a multiple of what it shows is a sign.
/// </summary>
internal static partial class HalfWritten
{
    private const int LeastData = 5_000;

    private const int DataPerCharacter = 10;

    // One or two stand on a finished page, such as a closed dialog
    private const int LeastPlaces = 5;

    public static bool IsIn(string html, HtmlOutline outline) =>
        LacksItsData(html, outline) || HasEmptyPlaces(html);

    private static bool LacksItsData(string html, HtmlOutline outline)
    {
        var data = DataText.CountIn(html);
        if (data < LeastData || outline.VisibleCharacters * DataPerCharacter > data) return false;

        // The outline stopped counting early
        var visible = HtmlOutline.Read(html, enough: data / DataPerCharacter + 1).VisibleCharacters;

        return visible * DataPerCharacter <= data;
    }

    // An app of components marks with a lone comment where one of them will stand
    private static bool HasEmptyPlaces(string html)
    {
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);

        for (var place = EmptyPlace().Match(html); place.Success; place = place.NextMatch())
        {
            var name = place.Groups["name"].Value;
            counts[name] = counts.GetValueOrDefault(name) + 1;
            if (counts[name] >= LeastPlaces) return true;
        }

        return false;
    }

    // Each part keeps what it took, or a long name would be tried at every length
    [GeneratedRegex("""<(?<name>(?>[a-z]+-[a-z0-9-]+))(?>[^<>]*)>(?>(?:<!---->)+)</\k<name>>""")]
    private static partial Regex EmptyPlace();
}
