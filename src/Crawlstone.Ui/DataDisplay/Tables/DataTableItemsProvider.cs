namespace Crawlstone.Ui.DataDisplay.Tables;

/// <summary>
/// Loads one page of a table's rows from a keyset-paged source.
/// </summary>
public delegate ValueTask<DataTablePage<TItem>> DataTableItemsProvider<TItem>(
    DataTableRequest request, CancellationToken ct);
