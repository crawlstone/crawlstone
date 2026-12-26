using System.Text;

namespace Crawlstone.Engine.Features.Content.Documents.Pdf;

/// <summary>
/// Removes running heads, footers and page numbers, which recur at the same height on most pages.
/// </summary>
public static class PdfFurniture
{
    private const double MinShare = 0.6;

    // Only what stands in the outer part of a page is asked, a table goes on at one height too
    private const double Margin = 0.15;

    // Lines this far apart, in points, are at the same height
    private const double Tolerance = 4;

    // So many pages in a row have the title of their chapter at the top; it stays where the chapter starts
    private const int MinRun = 3;

    public static IReadOnlyList<PdfPage> Without(IReadOnlyList<PdfPage> pages)
    {
        // The left and the right pages of a book differ
        var repeated = new[] { 0, 1 }
            .Select(side => pages.Where(page => page.Number % 2 == side).ToList())
            .Append(pages)
            .SelectMany(RepeatedIn)
            .ToHashSet();
        var chapters = ChaptersOf(pages);

        return [.. pages.Select(page => Without(page, (line, region) => IsRepeated(line, region, page.Number)))];

        bool IsRepeated(PdfLine line, PdfRegion region, int page) =>
            KeysOf(line, region).Any(key => repeated.Contains(key) || chapters.Contains((page, key)));
    }

    // Only the first and the last line of a page are asked, others may be the head of a table that goes on
    private static HashSet<(int Page, (string, int) Key)> ChaptersOf(IReadOnlyList<PdfPage> pages)
    {
        var found = new HashSet<(int, (string, int))>();
        var places = pages
            .SelectMany(OuterKeysOf)
            .GroupBy(place => place.Key, place => place.Page);

        foreach (var place in places)
        {
            var run = new List<int>();

            foreach (var page in place)
            {
                // Left and right pages may differ here as well
                if (run.Count > 0 && page - run[^1] > 2) EndRun();
                run.Add(page);
            }

            EndRun();

            void EndRun()
            {
                if (run.Count >= MinRun) found.UnionWith(run.Skip(1).Select(page => (page, place.Key)));
                run.Clear();
            }
        }

        return found;
    }

    private static IEnumerable<(int Page, (string, int) Key)> OuterKeysOf(PdfPage page)
    {
        var lines = page.Regions
            .Where(region => !region.IsAside)
            .SelectMany(InMarginOf)
            .OrderBy(found => found.Line.Baseline)
            .ToList();
        if (lines.Count == 0) return [];

        return KeysOf(lines[0].Line, lines[0].Region)
            .Concat(KeysOf(lines[^1].Line, lines[^1].Region))
            .Distinct()
            .Select(key => (page.Number, key));
    }

    // A page that holds nothing else is no frame around another text
    private static PdfPage Without(PdfPage page, Func<PdfLine, PdfRegion, bool> isRepeated)
    {
        var regions = page.Regions
            .Select(region => region with { Lines = [.. region.Lines.Where(line => !IsFurniture(line, region))] })
            .Where(region => region.Table is not null || region.Lines.Count > 0)
            .ToList();

        return regions.Count == 0
            ? page
            : page with { Regions = regions };

        bool IsFurniture(PdfLine line, PdfRegion region) => IsInMargin(line, region) && isRepeated(line, region);
    }

    private static IEnumerable<(string, int)> RepeatedIn(IReadOnlyList<PdfPage> pages)
    {
        if (pages.Count < 2) return [];

        return pages
            .SelectMany(page => page.Regions
                .SelectMany(InMarginOf)
                .SelectMany(found => KeysOf(found.Line, found.Region))
                .Distinct())
            .CountBy(key => key)
            .Where(counted => counted.Value >= 2 && counted.Value >= MinShare * pages.Count)
            .Select(counted => counted.Key);
    }

    private static IEnumerable<(PdfLine Line, PdfRegion Region)> InMarginOf(PdfRegion region) =>
        region.Lines
            .Where(line => IsInMargin(line, region))
            .Select(line => (line, region));

    private static bool IsInMargin(PdfLine line, PdfRegion region) =>
        line.Baseline < Margin * region.Height || line.Baseline > (1 - Margin) * region.Height;

    // Two bands that overlap, so a small shift never falls between them
    private static IEnumerable<(string Text, int Height)> KeysOf(PdfLine line, PdfRegion region)
    {
        var text = WithoutNumbers(line.Text);
        var band = (region.Height - line.Baseline) / Tolerance;

        return
        [
            (text, 2 * (int)band),
            (text, 2 * (int)(band + 0.5) + 1)
        ];
    }

    private static string WithoutNumbers(string text)
    {
        var plain = new StringBuilder();

        foreach (var word in text.Split(' '))
        {
            plain.Append(word.Any(char.IsAsciiDigit) || IsRoman(word) ? "#" : word).Append(' ');
        }

        return plain.ToString();
    }

    private static bool IsRoman(string word) => word.Length <= 6 && word.All(character => "ivxlc".Contains(character));
}
