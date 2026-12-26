using AngleSharp.Dom;
using Crawlstone.Engine.Content.Dom;
using Crawlstone.Engine.Content.Pipeline;

namespace Crawlstone.Engine.Content.Markdown;

// A column span leaves empty cells, a row span repeats its value
/// <summary>
/// The cells of a table in their columns.
/// </summary>
public sealed class TableGrid
{
    private const int MaxColumnSpan = 100;

    private const int MaxRowSpan = 1_000;

    // A longer value is not repeated down its rows
    private const int MaxRepeated = 500;

    private const string TooLarge = "A table too large to line up its cells was written as text.";

    private readonly List<Dictionary<int, INode>> _values;

    // The columns cells of the rows above take in each row
    private readonly List<List<ColumnSpan>> _taken;

    private TableGrid(int rows)
    {
        _values = [.. Enumerable.Range(0, rows).Select(_ => new Dictionary<int, INode>())];
        _taken = [.. Enumerable.Range(0, rows).Select(_ => new List<ColumnSpan>())];
    }

    /// <summary>
    /// Every row filled up to the last column that holds a cell; null when that is past the budget.
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<INode?>>? Of(IReadOnlyList<IElement> rows, PageBudget budget)
    {
        var grid = new TableGrid(rows.Count);

        for (var row = 0; row < rows.Count; row++)
        {
            if (!grid.TryPlace(rows[row], row, budget)) return null;
        }

        var columns = grid._values.Max(cells => cells.Count == 0 ? 0 : cells.Keys.Max() + 1);

        return budget.TryAddNodes((long)rows.Count * columns, TooLarge)
            ? [.. grid._values.Select(cells => Filled(cells, columns))]
            : null;
    }

    private bool TryPlace(IElement cells, int row, PageBudget budget)
    {
        var taken = new Queue<ColumnSpan>(_taken[row].OrderBy(span => span.Start));
        var column = 0;

        foreach (var cell in cells.Children.Where(cell => cell.LocalName is "td" or "th"))
        {
            while (taken.TryPeek(out var next) && next.Start <= column)
            {
                column = Math.Max(column, taken.Dequeue().End);
            }

            var span = new ColumnSpan(column, column + SpanOf(cell, "colspan", MaxColumnSpan));
            var height = Math.Min(SpanOf(cell, "rowspan", MaxRowSpan), _values.Count - row);
            _values[row].TryAdd(column, cell);
            if (height > 1 && !TryRepeat(cell, span, (row + 1)..(row + height), budget)) return false;

            column = span.End;
        }

        return true;
    }

    private bool TryRepeat(IElement cell, ColumnSpan span, Range rows, PageBudget budget)
    {
        var (first, count) = rows.GetOffsetAndLength(_values.Count);
        var repeats = cell.TextContent.Length <= MaxRepeated;
        var nodes = repeats ? cell.Nodes(budget.Token).Count() : 1;
        if (!budget.TryAddNodes((long)nodes * count, TooLarge)) return false;

        for (var below = first; below < first + count; below++)
        {
            _taken[below].Add(span);
            if (repeats) _values[below].TryAdd(span.Start, cell.Clone());
        }

        return true;
    }

    private static int SpanOf(IElement cell, string name, int max) =>
        int.TryParse(cell.GetAttribute(name), out var span)
            ? Math.Clamp(span, 1, max)
            : 1;

    private static IReadOnlyList<INode?> Filled(Dictionary<int, INode> cells, int columns) =>
        [.. Enumerable.Range(0, columns).Select(column => cells.GetValueOrDefault(column))];
}
