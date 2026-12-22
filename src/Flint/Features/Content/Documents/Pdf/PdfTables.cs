using Tabula;
using Tabula.Extractors;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;

namespace Flint.Features.Content.Documents.Pdf;

// Tables whose cells have rules around them; the words come from the page, so links and spaces stay right
public static class PdfTables
{
    // Tabula looks for the corners among all lines, and a drawing has thousands of them
    private const int MaxRulings = 2_000;

    // A frame around text is no table, nor is a form or a grid of a chart
    private const double MinFilled = 0.4;

    private static readonly SpreadsheetExtractionAlgorithm Ruled = new();

    public static IReadOnlyList<PdfTable> Of(Page page, List<PdfWord> words)
    {
        var rulings = PdfRulings.Of(page);
        if (rulings.Count is < 4 or > MaxRulings) return [];

        // Without its text, which the words of the page stand for
        var area = new PageArea(
            page.CropBox.Bounds, 0, page.Number, page, [], rulings, 1, 1, new RectangleSpatialIndex<TextElement>());

        return
        [
            .. Ruled
                .Extract(area)
                .Where(table => table.RowCount > 1 && table.ColumnCount > 1)
                .Select(table => Taken(table, words))
                .OfType<PdfTable>()
        ];
    }

    // The words of the table leave the text around it
    private static PdfTable? Taken(Table table, List<PdfWord> words)
    {
        var inside = words
            .Where(word => Holds(table.BoundingBox, word))
            .ToList();
        var rows = table.Rows
            .Select(row => LinesOf(row, inside))
            .Where(row => row.Any(cell => cell.Count > 0))
            .ToList();

        var cells = rows.Sum(row => row.Count);
        var filled = rows.Sum(row => row.Count(cell => cell.Count > 0));
        if (rows.Count < 2 || filled < MinFilled * cells) return null;

        words.RemoveAll(new HashSet<PdfWord>(inside, ReferenceEqualityComparer.Instance).Contains);
        return new PdfTable(table.BoundingBox.Top, rows);
    }

    private static IReadOnlyList<IReadOnlyList<PdfLine>> LinesOf(IReadOnlyList<Cell> row, List<PdfWord> words) =>
    [
        .. row.Select(cell => PdfLines.Joined(PdfLines.Of(words.Where(word => Holds(cell.BoundingBox, word)))))
    ];

    private static bool Holds(PdfRectangle area, PdfWord word) =>
        word.Center.X > area.Left
        && word.Center.X <= area.Right
        && word.Center.Y > area.Bottom
        && word.Center.Y <= area.Top;
}
