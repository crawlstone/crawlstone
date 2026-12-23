using System.Globalization;
using Crawlstone.Components.Ui.DataDisplay;

namespace Crawlstone.Tests.Components.Ui.DataDisplay.Support;

// A keyset-paged source in memory that records every request; its cursor is the offset of the next page, and a
// descending sort serves the jobs in reverse, as an API that orders by the column would
public sealed class JobSource(IReadOnlyList<JobRow> jobs)
{
    private readonly List<DataTableRequest> _requests = [];

    public IReadOnlyList<DataTableRequest> Requests => _requests;

    // Every page waits for this gate while it is set, so a test sees the table before the rows arrive
    public TaskCompletionSource? Gate { get; set; }

    // Every page after the first waits for this gate, so a test sees the first page's rows beside skeleton rows
    public TaskCompletionSource? LaterPagesGate { get; set; }

    // Each page states how many jobs the source holds, as an API that counts them would
    public bool StatesTotal { get; set; }

    public bool Fails { get; set; }

    // Every page comes back without rows but with a cursor, as a broken API might
    public bool ReturnsNoRows { get; set; }

    // Every page after the first names its own cursor as the next, as a broken API might
    public bool RepeatsCursor { get; set; }

    public async ValueTask<DataTablePage<JobRow>> ProvideAsync(DataTableRequest request, CancellationToken ct)
    {
        _requests.Add(request);
        if (Gate is { } gate) await gate.Task;
        if (request.Cursor is not null && LaterPagesGate is { } laterPages) await laterPages.Task;
        if (Fails) throw new HttpRequestException("The jobs API is unreachable");

        var offset = request.Cursor is null
            ? 0
            : int.Parse(request.Cursor, CultureInfo.InvariantCulture);

        var size = ReturnsNoRows
            ? 0
            : request.Count;

        var ordered = request.Sort is { Direction: DataTableSortDirection.Descending }
            ? jobs.Reverse()
            : jobs;

        var page = ordered
            .Skip(offset)
            .Take(size)
            .ToList();

        var end = offset + page.Count;
        var next = end < jobs.Count
            ? end.ToString(CultureInfo.InvariantCulture)
            : null;

        if (RepeatsCursor && request.Cursor is not null) next = request.Cursor;

        var total = StatesTotal
            ? jobs.Count
            : (int?)null;

        return new DataTablePage<JobRow>(page, next, total);
    }
}
