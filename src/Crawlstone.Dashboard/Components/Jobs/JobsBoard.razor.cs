using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Engine.Jobs.Views;
using Crawlstone.Ui.DataDisplay.Tables;

namespace Crawlstone.Dashboard.Components.Jobs;

public partial class JobsBoard
{
    // The first time before the keys are read, so the rows don't wait for them
    private void ShowFiltered()
    {
        var filter = FilterOf();
        if (_rows.Provider is not null && filter == _filter) return;

        _filter = filter;
        _rows.Show(
            (request, ct) => LoadAsync(filter, request, ct),
            (page, atMost, ct) =>
            {
                var shown = ShownJobs.Of(page.Items, olderFollow: page.NextCursor is not null);
                return Jobs.CountUnshownAsync(filter, shown, atMost, ct);
            });
    }

    private JobRowFilter FilterOf() =>
        new(
            Status: ParseOf<JobStatus>(Status),
            Kind: ParseOf<JobKind>(Kind),
            KeyId: Guid.TryParse(Key, out var key) ? key : null);

    private async ValueTask<DataTablePage<JobRow>> LoadAsync(
        JobRowFilter filter, DataTableRequest request, CancellationToken ct)
    {
        var slice = await Jobs.ListAsync(filter, request.Cursor, request.Count, ct);

        return new DataTablePage<JobRow>(slice.Rows, slice.NextCursor, slice.Total);
    }

    private static TEnum? ParseOf<TEnum>(string? value)
        where TEnum : struct, Enum =>
        Enum.TryParse<TEnum>(value, ignoreCase: true, out var parsed) && Enum.IsDefined(parsed)
            ? parsed
            : null;
}
