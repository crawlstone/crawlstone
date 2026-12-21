using AngleSharp.Dom;

namespace Flint.Features.Content.Markdown;

// A table's cells in their columns: a column span leaves empty cells, a row span repeats its value
public static class TableGrid
{
    private const int MaxColumnSpan = 100;

    private const int MaxRowSpan = 1_000;

    // Past this many places the spans are ignored, a few attributes would otherwise ask for millions of cells
    private const int MaxCells = 100_000;

    // A longer value is not repeated down its rows
    private const int MaxRepeated = 500;

    public static IReadOnlyList<IReadOnlyList<INode?>> Of(
        IReadOnlyList<IElement> rows, CancellationToken cancellationToken)
    {
        var grid = rows.Select(_ => new SortedDictionary<int, INode?>()).ToList();
        var places = 0;

        for (var row = 0; row < rows.Count; row++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var column = 0;

            foreach (var cell in rows[row].Children.Where(cell => cell.LocalName is "td" or "th"))
            {
                while (grid[row].ContainsKey(column))
                {
                    column++;
                }

                var spans = places < MaxCells;
                var width = spans ? SpanOf(cell, "colspan", MaxColumnSpan) : 1;
                var height = spans ? Math.Min(SpanOf(cell, "rowspan", MaxRowSpan), rows.Count - row) : 1;
                places += width * height;
                Place(grid, cell, new CellArea(Row: row, Column: column, Width: width, Height: height));
                column += width;
            }
        }

        var columns = grid.Max(cells => cells.Count == 0 ? 0 : cells.Keys.Last() + 1);
        return [.. grid.Select(cells => Padded(cells, columns))];
    }

    private static int SpanOf(IElement cell, string name, int max) =>
        int.TryParse(cell.GetAttribute(name), out var span)
            ? Math.Clamp(span, 1, max)
            : 1;

    private static void Place(List<SortedDictionary<int, INode?>> grid, IElement cell, CellArea area)
    {
        var repeats = area.Height > 1 && cell.TextContent.Length <= MaxRepeated;
        grid[area.Row][area.Column] = cell;

        for (var down = 0; down < area.Height; down++)
        {
            for (var across = 0; across < area.Width; across++)
            {
                if (down == 0 && across == 0) continue;

                var value = across == 0 && repeats ? cell.Clone() : null;
                grid[area.Row + down].TryAdd(area.Column + across, value);
            }
        }
    }

    private static IReadOnlyList<INode?> Padded(SortedDictionary<int, INode?> cells, int columns) =>
        [.. Enumerable.Range(0, columns).Select(column => cells.GetValueOrDefault(column))];
}
