using Marten;

namespace Crawlstone.Engine.Features.Audit;

/// <summary>Reads the audit log, the newest entry first.</summary>
public sealed class AuditLog(IDocumentStore store, IEnumerable<IAuditSource> sources) : IAuditReader
{
    // However many a caller asks for, one page is all it gets
    public const int MostEntries = 200;

    // The actors a filter offers; past that, a name is still found by its link
    private const int MostActors = 200;

    public IReadOnlyList<string> Areas { get; } =
        [.. sources.Select(source => source.Area).Distinct().Order(StringComparer.Ordinal)];

    public async Task<IReadOnlyList<string>> ListActorsAsync(CancellationToken cancellationToken)
    {
        await using var session = store.QuerySession();
        var actors = await session
            .Query<AuditEntry>()
            .Select(entry => entry.Actor!)
            .Distinct()
            .Take(MostActors)
            .ToListAsync(cancellationToken);

        var names = actors
            .Select(actor => (string?)actor ?? AuditEntry.Crawlstone)
            .Distinct()
            .Order(StringComparer.CurrentCultureIgnoreCase);

        return [.. names];
    }

    /// <summary>
    /// The first `count` entries after `after`, the last one of the page before, or from the newest without one.
    /// </summary>
    public async Task<IReadOnlyList<AuditEntry>> ListAsync(
        AuditFilter filter, AuditEntry? after, int count, CancellationToken cancellationToken)
    {
        await using var session = store.QuerySession();
        var entries = Filtered(session.Query<AuditEntry>(), filter);

        if (after is not null)
        {
            var (id, at) = (after.Id, after.At);
            entries = entries.Where(entry => entry.At < at || (entry.At == at && entry.Id.CompareTo(id) < 0));
        }

        return await entries
            .OrderByDescending(entry => entry.At)
            .ThenByDescending(entry => entry.Id)
            .Take(Math.Clamp(count, 0, MostEntries))
            .ToListAsync(cancellationToken);
    }

    private static IQueryable<AuditEntry> Filtered(IQueryable<AuditEntry> entries, AuditFilter filter)
    {
        if (filter.Actor is AuditEntry.Crawlstone)
            entries = entries.Where(entry => string.IsNullOrEmpty(entry.Actor) || entry.Actor == AuditEntry.Crawlstone);
        else if (filter.Actor is { } actor)
            entries = entries.Where(entry => entry.Actor == actor);

        if (filter.Area is { } area) entries = entries.Where(entry => entry.Area == area);
        // Postgres takes a time with an offset only as the same moment in UTC
        if (filter.From?.ToUniversalTime() is { } from) entries = entries.Where(entry => entry.At >= from);
        if (filter.Until?.ToUniversalTime() is { } until) entries = entries.Where(entry => entry.At < until);

        return entries;
    }
}
