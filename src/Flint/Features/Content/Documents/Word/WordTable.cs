using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Wordprocessing;

namespace Flint.Features.Content.Documents.Word;

// A cell that goes on below stands in every row in Word; its text is read once, where it starts
public static class WordTable
{
    // Word itself has no more columns
    private const int MaxColumns = 63;

    public static IReadOnlyList<IReadOnlyList<WordCell>> RowsOf(Table table)
    {
        var rows = new List<IReadOnlyList<WordCell>>();

        // The columns where a cell goes on below
        var open = new HashSet<int>();

        foreach (var row in Unwrapped<TableRow>(table))
        {
            if (row.TableRowProperties?.GetFirstChild<Deleted>() is null) rows.Add(CellsOf(row, open));
        }

        return rows;
    }

    private static List<WordCell> CellsOf(TableRow row, HashSet<int> open)
    {
        var cells = new List<WordCell>();
        var column = Math.Clamp(row.TableRowProperties?.GetFirstChild<GridBefore>()?.Val?.Value ?? 0, 0, MaxColumns);
        if (column > 0) cells.Add(new WordCell(null, column));

        foreach (var cell in Unwrapped<TableCell>(row))
        {
            var properties = cell.TableCellProperties;
            var merge = properties?.VerticalMerge;
            var columns = Math.Clamp(properties?.GridSpan?.Val?.Value ?? 1, 1, MaxColumns);
            var isBelow = merge is not null && merge.Val?.Value != MergedCellValues.Restart && open.Contains(column);

            cells.Add(new WordCell(isBelow ? null : cell, columns));
            _ = merge is null ? open.Remove(column) : open.Add(column);
            column += columns;
        }

        return cells;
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
}
