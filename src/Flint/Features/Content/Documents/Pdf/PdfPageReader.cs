using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.DocumentLayoutAnalysis;
using UglyToad.PdfPig.DocumentLayoutAnalysis.WordExtractor;
using Link = UglyToad.PdfPig.Content.Hyperlink;
using PigWord = UglyToad.PdfPig.Content.Word;

namespace Flint.Features.Content.Documents.Pdf;

// One page as lines in reading order, with its ruled tables in their place
public static class PdfPageReader
{
    private static readonly string[] FixedFonts = ["mono", "courier", "consol", "menlo", "typewriter", "cmtt"];

    private static readonly string[] BoldFonts = ["bold", "black", "heavy", "demi", "cmbx", "-medi"];

    // A justified line may shrink its spaces to less than the fifth of the font size PdfPig asks for
    private const double MinSpace = 0.15;

    private static readonly NearestNeighbourWordExtractor Words = new(WordOptions());

    public static PdfPage Read(PdfDocument document, int number)
    {
        var page = document.GetPage(number);
        var written = page.Letters
            .Where(letter => !string.IsNullOrWhiteSpace(letter.Value))
            .ToList();
        if (written.Count == 0)
        {
            return new PdfPage(number, page.Height, [])
            {
                IsScanned = page.NumberOfImages > 0
            };
        }

        // The rest is a stamp in the margin or the names of an axis
        var orientation = written
            .CountBy(letter => letter.TextOrientation)
            .MaxBy(counted => counted.Value)
            .Key;
        var axes = new PdfAxes(orientation, page);
        var words = WordsOf(page, axes);
        var tables = orientation == TextOrientation.Horizontal ? PdfTables.Of(page, words) : [];

        return new PdfPage(number, axes.Height, RegionsOf(words, tables, axes.Width));
    }

    // On one thread, the others are for the documents beside it
    private static NearestNeighbourWordExtractor.NearestNeighbourWordExtractorOptions WordOptions() =>
        new()
        {
            MaxDegreeOfParallelism = 1,
            MaximumDistance = (left, right) => MinSpace * Math.Max(left.PointSize, right.PointSize)
        };

    private static List<PdfWord> WordsOf(Page page, PdfAxes axes)
    {
        var letters = page.Letters
            .Where(letter => letter.TextOrientation == axes.Orientation)
            .ToList();

        // Bold is often the same text printed twice
        var once = DuplicateOverlappingTextProcessor.Get(letters);
        var links = page.GetHyperlinks();

        return
        [
            .. Words
                .GetWords(once)
                .Where(word => !string.IsNullOrWhiteSpace(word.Text))
                .Select(word => WordOf(word, links, axes))
        ];
    }

    private static PdfWord WordOf(PigWord word, IReadOnlyList<Link> links, PdfAxes axes)
    {
        var letter = word.Letters[0];
        var font = letter.FontName ?? "";
        var text = PdfText.Of(word.Letters, axes);
        var baseline = axes.Turned(letter.StartBaseLine).Y;

        return new PdfWord(text, axes.Turned(word.BoundingBox), baseline, letter.PointSize)
        {
            IsBold = letter.FontDetails.IsBold || BoldFonts.Any(name => Names(font, name)),
            IsFixed = FixedFonts.Any(name => Names(font, name)),
            Link = links.FirstOrDefault(link => IsOn(link, word.BoundingBox.Centroid))?.Uri
        };
    }

    private static bool Names(string font, string part) => font.Contains(part, StringComparison.OrdinalIgnoreCase);

    private static bool IsOn(Link link, PdfPoint point) =>
        link.Bounds.Left <= point.X
        && link.Bounds.Right >= point.X
        && link.Bounds.Bottom <= point.Y
        && link.Bounds.Top >= point.Y;

    // The text above a table is read, then the table, then the text below it
    private static IReadOnlyList<PdfRegion> RegionsOf(
        List<PdfWord> words, IReadOnlyList<PdfTable> tables, double pageWidth)
    {
        var regions = new List<PdfRegion>();
        var rest = words;

        foreach (var table in tables.OrderByDescending(table => table.Top))
        {
            AddText(rest.Where(word => word.Baseline >= table.Top));
            regions.Add(new PdfRegion([]) { Table = table });
            rest = [.. rest.Where(word => word.Baseline < table.Top)];
        }

        AddText(rest);
        return regions;

        void AddText(IEnumerable<PdfWord> text) =>
            regions.AddRange(
                PdfColumns
                    .Of(PdfLines.Of(text), pageWidth)
                    .Select(lines => new PdfRegion(PdfLines.Joined(lines))));
    }
}
