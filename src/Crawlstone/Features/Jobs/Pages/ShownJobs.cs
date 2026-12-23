using Crawlstone.Components.Ui.DataDisplay;

namespace Crawlstone.Features.Jobs.Pages;

/// <summary>The rows at the top of the list: their ids, and the oldest of them while older ones follow.</summary>
public sealed record ShownJobs(Guid? From, IReadOnlyList<Guid> Ids)
{
    public static ShownJobs Of(DataTablePage<JobRow> page) =>
        new(
            page.NextCursor is null ? null : page.Items[^1].Id,
            [.. page.Items.Select(row => row.Id)]);
}
