using System.Globalization;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Activity.Queries;
using Crawlstone.Engine.ApiKeys;
using Marten;

namespace Crawlstone.Engine.Activity.Queries;

// Keyset over the start and the id, both of which never change
internal sealed class RequestLogReader(IDocumentStore store, ApiKeyAdministration keys, TimeProvider time)
    : IRequestLogReader
{
    public async Task<RequestSlice> ListAsync(
        RequestFilter filter, string? cursor, int count, CancellationToken cancellationToken)
    {
        await using var session = store.QuerySession();
        var records = session.Query<RequestRecord>().Matching(filter, time.GetUtcNow());
        if (PlaceOf(cursor) is var (at, id)) records = Older(records, at, id);

        var found = await records
            .OrderByDescending(record => record.At)
            .ThenByDescending(record => record.Id)
            .Take(count + 1)
            .ToListAsync(cancellationToken);

        var shown = found
            .Take(count)
            .ToList();
        var next = found.Count > count
            ? CursorOf(shown[^1])
            : null;

        return new RequestSlice(shown, next);
    }

    public async Task<int> CountUnshownAsync(
        RequestFilter filter, ShownRows shown, int atMost, CancellationToken cancellationToken)
    {
        await using var session = store.QuerySession();
        var records = session.Query<RequestRecord>().Matching(filter, time.GetUtcNow());
        var ids = shown.Ids.ToArray();

        // Several requests can start in one microsecond, so the rows shown are told by their ids, not by their times
        if (shown.From is { } from) records = records.Where(record => record.At >= from);

        var unshown = await records
            .Where(record => !ids.Contains(record.Id))
            .Select(record => record.Id)
            .Take(atMost)
            .ToListAsync(cancellationToken);

        return unshown.Count;
    }

    public async Task<IReadOnlyList<LoggedKey>> ListKeysAsync(CancellationToken cancellationToken)
    {
        var overviews = await keys.ListAsync(cancellationToken);

        return
        [
            .. overviews
                .Select(overview => new LoggedKey(overview.Key.Id, overview.Key.Name))
                .OrderBy(key => key.Name, StringComparer.CurrentCultureIgnoreCase)
        ];
    }

    // The first condition alone lets the index on the start skip what was shown already
    private static IQueryable<RequestRecord> Older(
        IQueryable<RequestRecord> records, DateTimeOffset at, Guid id) =>
        records.Where(record => record.At <= at && (record.At < at || record.Id.CompareTo(id) < 0));

    private static string CursorOf(RequestRecord record) => $"{record.At.UtcTicks}.{record.Id:N}";

    private static (DateTimeOffset At, Guid Id)? PlaceOf(string? cursor) =>
        cursor?.Split('.') is [var ticks, var id]
        && long.TryParse(ticks, CultureInfo.InvariantCulture, out var at)
        && Guid.TryParseExact(id, "N", out var record)
            ? (new DateTimeOffset(at, TimeSpan.Zero), record)
            : null;
}
