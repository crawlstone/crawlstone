namespace Crawlstone.Ui.DataDisplay.Tables;

/// <summary>
/// The order of a table: the column it is sorted by and the direction.
/// </summary>
/// <param name="Column">The sort key of the column.</param>
/// <param name="Direction">Whether the values ascend or descend.</param>
public sealed record DataTableSort(string Column, DataTableSortDirection Direction);
