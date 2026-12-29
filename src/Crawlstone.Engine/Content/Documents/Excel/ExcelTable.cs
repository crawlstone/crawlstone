namespace Crawlstone.Engine.Content.Documents.Excel;

/// <summary>
/// The rows of a sheet that hold anything, and the columns any of them uses.
/// </summary>
public sealed class ExcelTable(int maxCells)
{
    private readonly List<SortedList<int, string>> _rows = [];

    // A cell far to the right gives every row one more column, not all those before it
    private readonly SortedSet<int> _columns = [];

    public IReadOnlyList<SortedList<int, string>> Rows => _rows;

    public IReadOnlyCollection<int> Columns => _columns;

    /// <summary>
    /// How many cells the table has once every row is as wide as the widest.
    /// </summary>
    public int Cells => _rows.Count * _columns.Count;

    /// <summary>
    /// Whether rows were left out.
    /// </summary>
    public bool IsCut { get; private set; }

    /// <summary>
    /// Adds a row unless the table would grow past its limit; an empty one is passed by.
    /// </summary>
    public bool TryAdd(SortedList<int, string> row)
    {
        if (row.Count == 0) return true;

        var added = row.Keys.Count(column => !_columns.Contains(column));
        IsCut = (_rows.Count + 1L) * (_columns.Count + added) > maxCells;
        if (IsCut) return false;

        _rows.Add(row);
        _columns.UnionWith(row.Keys);
        return true;
    }
}
