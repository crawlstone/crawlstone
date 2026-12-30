using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Activity.Queries;
using Crawlstone.Ui.DataDisplay.Tables;

namespace Crawlstone.Dashboard.Components.Activity;

public partial class RequestLogBoard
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
                var shown = ShownRows.Of(page.Items, olderFollow: page.NextCursor is not null);
                return Log.CountUnshownAsync(filter, shown, atMost, ct);
            });
    }

    private RequestFilter FilterOf() =>
        new()
        {
            Kind = ParseOf<RequestKind>(Kind),
            Outcome = ParseOf<RequestOutcome>(Outcome),
            Host = Host,
            WithoutHost = NoHost is true && string.IsNullOrEmpty(Host),
            KeyId = Guid.TryParse(Key, out var key) ? key : null,
            ErrorCode = Error,
            Search = Search,
            Window = WindowOf(RangeValue)
        };

    private async ValueTask<DataTablePage<RequestRecord>> LoadAsync(
        RequestFilter filter, DataTableRequest request, CancellationToken ct)
    {
        var slice = await Log.ListAsync(filter, request.Cursor, request.Count, ct);

        return new DataTablePage<RequestRecord>(slice.Records, slice.NextCursor);
    }

    private static TEnum? ParseOf<TEnum>(string? value)
        where TEnum : struct, Enum =>
        Enum.TryParse<TEnum>(value, ignoreCase: true, out var parsed) && Enum.IsDefined(parsed)
            ? parsed
            : null;

    private static TimeSpan? WindowOf(string range) =>
        range switch
        {
            "1h" => TimeSpan.FromHours(1),
            "24h" => TimeSpan.FromHours(24),
            "30d" => TimeSpan.FromDays(30),
            "all" => null,
            _ => TimeSpan.FromDays(7)
        };
}
