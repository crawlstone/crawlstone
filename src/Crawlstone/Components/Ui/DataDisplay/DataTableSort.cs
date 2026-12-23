namespace Crawlstone.Components.Ui.DataDisplay;

/// <summary>The column a table is sorted by, named by its sort key, and the direction.</summary>
public sealed record DataTableSort(string Column, DataTableSortDirection Direction);
