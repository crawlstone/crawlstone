using Crawlstone.Components.Ui.DataDisplay;

namespace Crawlstone.Features.Activity;

/// <summary>The rows at the top of the log: their ids, and the start of the oldest while older ones follow.</summary>
public sealed record ShownRows(DateTimeOffset? From, IReadOnlyList<Guid> Ids)
{
    public static ShownRows Of(DataTablePage<RequestRecord> page) =>
        new(
            page.NextCursor is null ? null : page.Items[^1].At,
            [.. page.Items.Select(record => record.Id)]);
}
