using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Wordprocessing;

namespace Crawlstone.Engine.Features.Content.Documents.Word;

/// <summary>
/// Reads the cells of a Word table with the columns and rows each takes.
/// </summary>
public static class WordTable
{
    // Word itself has no more columns
    private const int MaxColumns = 63;

    public static IReadOnlyList<IReadOnlyList<WordCell>> RowsOf(Table table)
    {
        var rows = new List<List<Placed>>();

        // The cell that goes on below, by its column
        var open = new Dictionary<int, Placed>();

        foreach (var row in Unwrapped<TableRow>(table))
        {
            if (row.TableRowProperties?.GetFirstChild<Deleted>() is null) rows.Add(PlacedIn(row, open));
        }

        return
        [
            .. rows.Select(row => (IReadOnlyList<WordCell>)
            [
                .. row.Select(cell => new WordCell(cell.Cell, cell.Columns, cell.Rows))
            ])
        ];
    }

    private static List<Placed> PlacedIn(TableRow row, Dictionary<int, Placed> open)
    {
        var placed = new List<Placed>();
        var column = Math.Clamp(row.TableRowProperties?.GetFirstChild<GridBefore>()?.Val?.Value ?? 0, 0, MaxColumns);
        if (column > 0) placed.Add(new Placed(null, column));

        foreach (var cell in Unwrapped<TableCell>(row))
        {
            var properties = cell.TableCellProperties;
            var merge = properties?.VerticalMerge;
            var isBelow = merge is not null && merge.Val?.Value != MergedCellValues.Restart;
            var columns = Math.Clamp(properties?.GridSpan?.Val?.Value ?? 1, 1, MaxColumns);

            if (isBelow && open.TryGetValue(column, out var above))
            {
                above.Rows++;
            }
            else
            {
                var started = new Placed(cell, columns);
                placed.Add(started);
                open.Remove(column);
                if (merge is not null) open[column] = started;
            }

            column += columns;
        }

        return placed;
    }

    // Rows and cells may stand in a content control
    private static IEnumerable<T> Unwrapped<T>(OpenXmlElement parent) where T : OpenXmlElement
    {
        foreach (var child in parent.ChildElements)
        {
            if (child is T found)
            {
                yield return found;
            }
            else if (child is SdtRow or SdtCell or SdtContentRow or SdtContentCell)
            {
                foreach (var inner in Unwrapped<T>(child))
                {
                    yield return inner;
                }
            }
        }
    }

    private sealed class Placed(TableCell? cell, int columns)
    {
        public TableCell? Cell => cell;

        public int Columns => columns;

        public int Rows { get; set; } = 1;
    }
}
