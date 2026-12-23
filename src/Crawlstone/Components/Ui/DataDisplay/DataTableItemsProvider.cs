namespace Crawlstone.Components.Ui.DataDisplay;

/// <summary>Loads one page of a table's rows, as a keyset-paged API returns it (architecture §5).</summary>
public delegate ValueTask<DataTablePage<TItem>> DataTableItemsProvider<TItem>(
    DataTableRequest request, CancellationToken ct);
