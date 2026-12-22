using System.Text;

namespace Flint.Features.Content.Documents.Pdf;

// Running heads, footers and page numbers: lines that come again at the same height on most pages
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

        return [.. pages.Select(page => Without(page, line => IsRepeated(line, page)))];

        bool IsRepeated(PdfLine line, PdfPage page) =>
            KeysOf(line, page).Any(key => repeated.Contains(key) || chapters.Contains((page.Number, key)));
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
        var lines = page.Lines
            .Where(line => IsInMargin(line, page))
            .OrderBy(line => line.Baseline)
            .ToList();
        if (lines.Count == 0) return [];

        return KeysOf(lines[0], page)
            .Concat(KeysOf(lines[^1], page))
            .Distinct()
            .Select(key => (page.Number, key));
    }

    // A page that holds nothing else is no frame around another text
    private static PdfPage Without(PdfPage page, Func<PdfLine, bool> isRepeated)
    {
        var regions = page.Regions
            .Select(region => region with { Lines = [.. region.Lines.Where(line => !IsFurniture(line))] })
            .ToList();
        var isEmpty = regions.All(region => region.Table is null && region.Lines.Count == 0);

        return isEmpty
            ? page
            : page with { Regions = regions };

        bool IsFurniture(PdfLine line) => IsInMargin(line, page) && isRepeated(line);
    }

    private static IEnumerable<(string, int)> RepeatedIn(IReadOnlyList<PdfPage> pages)
    {
        if (pages.Count < 2) return [];

        return pages
            .SelectMany(page => page.Lines
                .Where(line => IsInMargin(line, page))
                .SelectMany(line => KeysOf(line, page))
                .Distinct())
            .CountBy(key => key)
            .Where(counted => counted.Value >= 2 && counted.Value >= MinShare * pages.Count)
            .Select(counted => counted.Key);
    }

    private static bool IsInMargin(PdfLine line, PdfPage page) =>
        line.Baseline < Margin * page.Height || line.Baseline > (1 - Margin) * page.Height;

    // Two bands that overlap, so a small shift never falls between them
    private static IEnumerable<(string Text, int Height)> KeysOf(PdfLine line, PdfPage page)
    {
        var text = WithoutNumbers(line.Text);
        var band = (page.Height - line.Baseline) / Tolerance;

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
