namespace Crawlstone.Ui.DataDisplay.Tables;

/// <summary>
/// What a table asks its items provider for: the page after a cursor, of a size, in a sort order.
/// </summary>
/// <param name="Cursor">The cursor the previous page returned, or null for the first page.</param>
/// <param name="Count">How many items the page holds at most.</param>
/// <param name="Sort">The order the person chose, or null for the source's own.</param>
public sealed record DataTableRequest(
    string? Cursor,
    int Count,
    DataTableSort? Sort
);
