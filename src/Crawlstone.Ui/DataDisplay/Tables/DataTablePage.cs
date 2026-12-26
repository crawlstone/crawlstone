namespace Crawlstone.Ui.DataDisplay.Tables;

/// <summary>
/// One page of a keyset-paged source.
/// </summary>
/// <param name="Items">The rows of this page, in the source's order.</param>
/// <param name="NextCursor">The cursor of the page after this one, <c>null</c> on the last page.</param>
/// <param name="TotalCount">
/// How many items the whole source holds, <c>null</c> when unknown; the table then grows a page at a time.
/// With a count, the table scrolls the full length at once, with skeleton rows until their pages arrive.
/// </param>
/// <param name="EndCursor">
/// The cursor after the last row, stated by a source that only grows at its end.
/// It is stated on the last page too, so that a finished walk can go on from there.
/// </param>
public sealed record DataTablePage<TItem>(
    IReadOnlyList<TItem> Items,
    string? NextCursor,
    int? TotalCount = null,
    string? EndCursor = null
);
