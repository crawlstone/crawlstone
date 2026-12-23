namespace Crawlstone.Components.Ui.DataDisplay;

/// <summary>One page of a keyset-paged source and the cursor of the page after it, null on the last page.</summary>
/// <param name="TotalCount">
/// How many items the whole source holds, when the API knows it: the table then scrolls the full length at once, with
/// skeleton rows until their pages arrive. Null leaves the count unknown, and the table grows a page at a time.
/// </param>
/// <param name="EndCursor">
/// The cursor after the last row, stated by a source that only grows at its end, on its last page too, so that a
/// finished walk can go on from there.
/// </param>
public sealed record DataTablePage<TItem>(
    IReadOnlyList<TItem> Items,
    string? NextCursor,
    int? TotalCount = null,
    string? EndCursor = null
);
