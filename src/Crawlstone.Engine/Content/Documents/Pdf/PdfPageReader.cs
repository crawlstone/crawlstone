using Crawlstone.Engine.Infrastructure.Errors;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.DocumentLayoutAnalysis;
using UglyToad.PdfPig.DocumentLayoutAnalysis.WordExtractor;
using Link = UglyToad.PdfPig.Content.Hyperlink;
using PigWord = UglyToad.PdfPig.Content.Word;

namespace Crawlstone.Engine.Content.Documents.Pdf;

/// <summary>
/// Reads one page as lines in reading order, with its ruled tables in their place.
/// </summary>
public static class PdfPageReader
{
    private static readonly string[] FixedFonts = ["mono", "courier", "consol", "menlo", "typewriter", "cmtt"];

    private static readonly string[] BoldFonts = ["bold", "black", "heavy", "demi", "cmbx", "-medi"];

    // A justified line may shrink its spaces to less than the fifth of the font size PdfPig asks for
    private const double MinSpace = 0.15;

    // Level text of this share is what a page says; less is the head of one that is turned as a whole
    private const double MinLevel = 0.2;

    private static readonly NearestNeighbourWordExtractor Words = new(WordOptions());

    public static PdfPage Read(PdfDocument document, int number)
    {
        var page = document.GetPage(number);
        var words = WordsOf(page);
        if (words.Count == 0)
        {
            return new PdfPage(number, [])
            {
                IsScanned = page.NumberOfImages > 0
            };
        }

        var main = MainAngleOf(words);
        var tables = PdfTables
            .Of(page, words)
            .ToLookup(table => table.Angle);
        var texts = words.ToLookup(word => word.Angle);
        var turned = texts
            .Select(text => text.Key)
            .Union(tables.Select(found => found.Key))
            .Where(angle => angle != main)
            .Order();

        return new PdfPage(number, [.. RegionsAt(main), .. turned.SelectMany(AsidesAt)]);

        IReadOnlyList<PdfRegion> RegionsAt(double angle) =>
            RegionsOf(texts[angle], tables[angle], new PdfAxes(angle, page));

        IEnumerable<PdfRegion> AsidesAt(double angle) =>
            RegionsAt(angle).Select(region => region with { IsAside = true });
    }

    // The names of what a figure shows can have more letters than the text below it
    private static double MainAngleOf(List<PdfWord> words)
    {
        var letters = words
            .GroupBy(word => word.Angle)
            .ToDictionary(turned => turned.Key, turned => turned.Sum(word => word.Text.Length));

        return letters.GetValueOrDefault(0) >= MinLevel * letters.Values.Sum()
            ? 0
            : letters.MaxBy(counted => counted.Value).Key;
    }

    // On one thread, the others are for the documents beside it
    private static NearestNeighbourWordExtractor.NearestNeighbourWordExtractorOptions WordOptions() =>
        new()
        {
            MaxDegreeOfParallelism = 1,
            MaximumDistance = (left, right) => MinSpace * Math.Max(left.PointSize, right.PointSize)
        };

    private static List<PdfWord> WordsOf(Page page)
    {
        if (page.Letters.All(letter => string.IsNullOrWhiteSpace(letter.Value))) return [];

        // Bold is often the same text printed twice
        var once = DuplicateOverlappingTextProcessor.Get(page.Letters);
        var links = LinksOf(page);

        return
        [
            .. Words
                .GetWords(once)
                .Where(word => !string.IsNullOrWhiteSpace(word.Text))
                .GroupBy(PdfAxes.AngleOf)
                .SelectMany(turned => WordsAt(turned, links, new PdfAxes(turned.Key, page)))
        ];
    }

    // One link without a place would take the text of the whole page along
    private static IReadOnlyList<Link> LinksOf(Page page)
    {
        try
        {
            return page.GetHyperlinks();
        }
        catch (Exception exception) when (exception is not (OutOfMemoryException or CrawlstoneException))
        {
            return [];
        }
    }

    private static IEnumerable<PdfWord> WordsAt(
        IGrouping<double, PigWord> turned, IReadOnlyList<Link> links, PdfAxes axes) =>
        turned.Select(word => WordOf(word, links, axes) with { Angle = turned.Key });

    private static PdfWord WordOf(PigWord word, IReadOnlyList<Link> links, PdfAxes axes)
    {
        var letter = word.Letters[0];
        var font = letter.FontName ?? "";
        var text = PdfText.Of(word.Letters, axes);
        var start = axes.Turned(letter.StartBaseLine);
        var place = word.BoundingBox.Centroid;

        return new PdfWord(text, axes.Turned(word.BoundingBox), start.Y, letter.PointSize)
        {
            Place = place,
            Start = start.X,
            End = axes.Turned(word.Letters[^1].EndBaseLine).X,
            Advance = AdvanceOf(word),
            IsBold = letter.FontDetails.IsBold || BoldFonts.Any(name => Names(font, name)),
            IsFixed = FixedFonts.Any(name => Names(font, name)),
            Link = links.FirstOrDefault(link => IsOn(link, place))?.Uri
        };
    }

    // Measured where it can be: a program may set each character on its own, further apart than the font says
    private static double AdvanceOf(PigWord word)
    {
        if (word.Letters.Count == 1) return word.Letters[0].Width;

        var (first, last) = (word.Letters[0].StartBaseLine, word.Letters[^1].StartBaseLine);
        return Math.Sqrt(Math.Pow(last.X - first.X, 2) + Math.Pow(last.Y - first.Y, 2)) / (word.Letters.Count - 1);
    }

    private static bool Names(string font, string part) => font.Contains(part, StringComparison.OrdinalIgnoreCase);

    private static bool IsOn(Link link, PdfPoint point) =>
        link.Bounds.Left <= point.X
        && link.Bounds.Right >= point.X
        && link.Bounds.Bottom <= point.Y
        && link.Bounds.Top >= point.Y;

    // The text above a table is read, then the table, then the text below it
    private static IReadOnlyList<PdfRegion> RegionsOf(
        IEnumerable<PdfWord> words, IEnumerable<PdfTable> tables, PdfAxes axes)
    {
        var regions = new List<PdfRegion>();
        var rest = words.ToList();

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
                    .Of(PdfLines.Of(text), axes.Width)
                    .Select(lines => new PdfRegion(PdfLines.Joined(lines)) { Height = axes.Height }));
    }
}
