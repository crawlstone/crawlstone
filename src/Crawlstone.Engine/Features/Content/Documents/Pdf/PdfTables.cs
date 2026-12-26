using Tabula;
using Tabula.Extractors;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;

namespace Crawlstone.Engine.Features.Content.Documents.Pdf;

/// <summary>
/// Finds tables whose cells have rules around them.
/// Their words come from the page, so links and spaces stay right.
/// </summary>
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

        var tables = TablesOf(page, rulings);
        var sides = tables
            .Where(table => (long)table.RowCount * table.ColumnCount <= PdfGrid.MaxPlaces)
            .SelectMany(table => PdfOpenSides.Of(table.BoundingBox, rulings))
            .ToList();

        // One that is none with its sides closed is taken as it is
        if (sides.Count > 0) tables = [.. TablesOf(page, [.. rulings, .. sides]), .. tables];

        return
        [
            .. tables
                .Select(table => Taken(table, words, page))
                .OfType<PdfTable>()
        ];
    }

    private static List<Table> TablesOf(Page page, List<Ruling> rulings)
    {
        // Without its text, which the words of the page stand for
        var area = new PageArea(
            page.CropBox.Bounds, 0, page.Number, page, [], rulings, 1, 1, new RectangleSpatialIndex<TextElement>());

        return
        [
            .. Ruled
                .Extract(area)
                .Where(table => table.RowCount > 1 && table.ColumnCount > 1)
        ];
    }

    // The words in its cells leave the text around it; one between the cells stays there
    private static PdfTable? Taken(Table table, List<PdfWord> words, Page page)
    {
        // Tabula fills its rows up with cells of no size
        var cells = table.Rows
            .SelectMany(row => row)
            .Select(cell => cell.BoundingBox)
            .Where(cell => cell.Width > 0 && cell.Height > 0)
            .ToList();
        if (PdfGrid.Of(cells) is not { } level) return null;

        // Its rows run as the words in most of its cells do
        var angle = AngleOf(HeldBy(level, words, word => word.Place));
        var axes = new PdfAxes(angle, page);
        var grid = angle == 0 ? level : PdfGrid.Of([.. cells.Select(axes.Turned)]);
        if (grid is null) return null;

        var held = HeldBy(grid, words, word => axes.Turned(word.Place));
        var area = axes.Turned(table.BoundingBox);
        if (IsWithinText(area, words.Where(word => word.Angle == angle), held)) return null;

        var rows = held
            .Select(cell => cell.Key.Row)
            .ToHashSet();
        var columns = held
            .Select(cell => cell.Key.Column)
            .ToHashSet();

        var cellsInRows = grid.Places.Count(place => rows.Contains(place.Row));
        if (rows.Count < 2 || columns.Count < 2 || held.Count < MinFilled * cellsInRows) return null;

        var taken = held.SelectMany(cell => cell);
        words.RemoveAll(new HashSet<PdfWord>(taken, ReferenceEqualityComparer.Instance).Contains);

        var lines = rows
            .Order()
            .Select(row => LinesOf(row, columns.Order(), held))
            .ToList();

        return new PdfTable(area.Top, [lines[0], .. lines.Skip(1).SelectMany(PdfStackedRows.Of)])
        {
            Angle = angle
        };
    }

    // Lines that begin left of the cells and go on between them have boxes to fill in at their end
    private static bool IsWithinText(
        PdfRectangle table, IEnumerable<PdfWord> words, ILookup<PdfPlace, PdfWord> held)
    {
        var taken = held
            .SelectMany(cell => cell)
            .ToHashSet<PdfWord>(ReferenceEqualityComparer.Instance);
        var lines = words
            .Where(word => word.Baseline > table.Bottom && word.Baseline < table.Top && !taken.Contains(word))
            .GroupBy(word => Math.Round(word.Baseline));

        return lines.Any(IsCut);

        bool IsCut(IEnumerable<PdfWord> line)
        {
            var ordered = line
                .OrderBy(word => word.Left)
                .ToList();
            var inside = ordered.FindIndex(word => word.Left > table.Left);

            return inside > 0
                && ordered[inside].Left < table.Right
                && ordered[inside].Left - ordered[inside - 1].Right < ordered[inside].Size;
        }
    }

    private static ILookup<PdfPlace, PdfWord> HeldBy(
        PdfGrid grid, List<PdfWord> words, Func<PdfWord, PdfPoint> pointOf) =>
        words
            .Select(word => (Word: word, Place: grid.PlaceOf(pointOf(word))))
            .Where(found => found.Place is not null)
            .ToLookup(found => found.Place!, found => found.Word);

    // Rules stand along the page, so a table in any other direction is a drawing. A row of turned heads is one row
    private static double AngleOf(ILookup<PdfPlace, PdfWord> held) =>
        held
            .GroupBy(cell => cell.Key.Row)
            .CountBy(MostTurned)
            .Where(angle => angle.Key % 90 == 0)
            .OrderBy(angle => angle.Key)
            .DefaultIfEmpty()
            .MaxBy(angle => angle.Value)
            .Key;

    private static double MostTurned(IEnumerable<IGrouping<PdfPlace, PdfWord>> row) =>
        row
            .CountBy(cell => cell.MaxBy(word => word.Text.Length)!.Angle)
            .OrderBy(angle => angle.Key)
            .MaxBy(angle => angle.Value)
            .Key;

    // A cell that goes on below or to the right stands once, where it starts
    private static IReadOnlyList<IReadOnlyList<PdfLine>> LinesOf(
        int row, IEnumerable<int> columns, ILookup<PdfPlace, PdfWord> held) =>
    [
        .. columns.Select(column => TextOf(held[new PdfPlace(row, column)]))
    ];

    // The heads of narrow columns are often turned
    private static IReadOnlyList<PdfLine> TextOf(IEnumerable<PdfWord> words) =>
    [
        .. words
            .GroupBy(word => word.Angle)
            .OrderBy(turned => turned.Key)
            .SelectMany(turned => PdfLines.Joined(PdfLines.Of(turned)))
    ];
}
