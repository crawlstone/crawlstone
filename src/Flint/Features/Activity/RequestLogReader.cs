using System.Globalization;
using Flint.Features.ApiKeys;
using Marten;

namespace Flint.Features.Activity;

// Keyset over the start and the id, both of which never change
internal sealed class RequestLogReader(IDocumentStore store, ApiKeyAdministration keys, TimeProvider time)
    : IRequestLogReader
{
    public async Task<RequestSlice> ListAsync(
        RequestFilter filter, string? cursor, int count, CancellationToken cancellationToken)
    {
        await using var session = store.QuerySession();
        var records = Filtered(session.Query<RequestRecord>(), filter);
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
        var records = Filtered(session.Query<RequestRecord>(), filter);
        var ids = shown.Ids.ToArray();

        // The database rounds to microseconds, so the rows shown are told by their ids, not by their times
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

    private IQueryable<RequestRecord> Filtered(IQueryable<RequestRecord> records, RequestFilter filter)
    {
        if (filter.Kind is { } kind) records = records.Where(record => record.Kind == kind);
        if (filter.Outcome is { } outcome) records = records.Where(record => record.Outcome == outcome);
        if (filter.KeyId is { } key) records = records.Where(record => record.KeyId == key);
        if (filter.ErrorCode is { } code) records = records.Where(record => record.ErrorCode == code);
        if (filter.Window is { } window)
        {
            var from = time.GetUtcNow() - window;
            records = records.Where(record => record.At >= from);
        }

        if (filter.Host is { Length: > 0 } host)
        {
            var exact = host.Trim().ToLowerInvariant();
            records = records.Where(record => record.Host == exact);
        }

        if (filter.WithoutHost) records = records.Where(record => string.IsNullOrEmpty(record.Host));

        return filter.Search?.Trim() is { Length: > 0 } search
            ? Matching(records, search)
            : records;
    }

    // A whole URL prefix matches the address; anything else starts a host, an address after its scheme or a query
    private static IQueryable<RequestRecord> Matching(IQueryable<RequestRecord> records, string search)
    {
        if (search.Contains("://", StringComparison.Ordinal))
            return records.Where(record => record.Target!.StartsWith(search));

        var host = search.ToLowerInvariant();
        var secure = $"https://{search}";
        var plain = $"http://{search}";

        return records.Where(record =>
            record.Host!.StartsWith(host)
            || record.Target!.StartsWith(search)
            || record.Target!.StartsWith(secure)
            || record.Target!.StartsWith(plain));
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
