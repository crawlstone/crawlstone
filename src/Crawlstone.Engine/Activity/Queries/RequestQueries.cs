using Crawlstone.Engine.Activity.Log;
using Marten;
using Marten.Linq.MatchesSql;

namespace Crawlstone.Engine.Activity.Queries;

// The filters as the database reads them; `RequestIndexes` has an index for each
internal static class RequestQueries
{
    // Of the address only the start is indexed: a B-tree refuses an entry of more than about 2,700 bytes
    public const int IndexedLength = 100;

    public const string TargetStart = "substr(data ->> 'Target', 1, 100)";

    extension(IQueryable<RequestRecord> records)
    {
        public IQueryable<RequestRecord> Matching(RequestFilter filter, DateTimeOffset now)
        {
            if (filter.Kind is { } kind) records = records.Where(record => record.Kind == kind);
            if (filter.Kinds is { } several)
            {
                var kinds = several.ToArray();
                records = records.Where(record => record.Kind.IsOneOf(kinds));
            }

            if (filter.Outcome is { } outcome) records = records.Where(record => record.Outcome == outcome);
            if (filter.KeyId is { } key) records = records.Where(record => record.KeyId == key);
            if (filter.KeyIds is { } keyIds)
            {
                var owners = keyIds.ToArray();
                records = records.Where(record => record.KeyId!.Value.IsOneOf(owners));
            }

            if (filter.ErrorCode is { } code) records = records.Where(record => record.ErrorCode == code);
            if (filter.Window is { } window)
            {
                var from = now - window;
                records = records.Where(record => record.At >= from);
            }

            if (filter.Host is { Length: > 0 } host)
            {
                var exact = host.Trim().ToLowerInvariant();
                records = records.Where(record => record.Host == exact);
            }

            if (filter.WithoutHost) records = records.Where(record => string.IsNullOrEmpty(record.Host));

            return filter.Search?.Trim() is { Length: > 0 } search
                ? records.StartingWith(search)
                : records;
        }

        // A whole URL prefix matches the address; anything else starts a host, an address after its scheme or a query
        private IQueryable<RequestRecord> StartingWith(string search)
        {
            if (search.Contains("://", StringComparison.Ordinal))
                return records.Where(record => record.MatchesSql(TargetLike, IndexedPattern(search), Pattern(search)));

            var host = Pattern(search.ToLowerInvariant());
            var secure = $"https://{search}";
            var plain = $"http://{search}";

            return records.Where(record => record.MatchesSql(
                $"(data ->> 'Host' like ? or {TargetLike} or {TargetLike} or {TargetLike})",
                host,
                IndexedPattern(search), Pattern(search),
                IndexedPattern(secure), Pattern(secure),
                IndexedPattern(plain), Pattern(plain)));
        }
    }

    private const string TargetLike = $"({TargetStart} like ? and data ->> 'Target' like ?)";

    // Whole characters, as `substr` counts them
    private static string IndexedPattern(string start) =>
        Pattern(string.Concat(start.EnumerateRunes().Take(IndexedLength)));

    private static string Pattern(string start)
    {
        var literal = start
            .Replace(@"\", @"\\", StringComparison.Ordinal)
            .Replace("%", @"\%", StringComparison.Ordinal)
            .Replace("_", @"\_", StringComparison.Ordinal);

        return $"{literal}%";
    }
}
