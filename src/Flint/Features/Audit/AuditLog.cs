using Marten;

namespace Flint.Features.Audit;

/// <summary>Reads the audit log, the newest entry first.</summary>
public sealed class AuditLog(IDocumentStore store)
{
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
            .Take(count)
            .ToListAsync(cancellationToken);
    }

    private static IQueryable<AuditEntry> Filtered(IQueryable<AuditEntry> entries, AuditFilter filter)
    {
        if (filter.Actor is { } actor) entries = entries.Where(entry => entry.Actor == actor);
        if (filter.Area is { } area) entries = entries.Where(entry => entry.Area == area);
        if (filter.From is { } from) entries = entries.Where(entry => entry.At >= from);
        if (filter.Until is { } until) entries = entries.Where(entry => entry.At < until);

        return entries;
    }
}
