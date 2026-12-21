using JasperFx.Events;
using Marten;
using Marten.Events.Projections;

namespace Flint.Features.Audit;

/// <summary>Writes an `AuditEntry` for every event a source names, in the transaction that appends it.</summary>
public sealed partial class AuditProjection : EventProjection
{
    private readonly Dictionary<Type, IAuditSource> _sources = [];

    public AuditProjection(IEnumerable<IAuditSource> sources)
    {
        foreach (var source in sources)
        {
            foreach (var type in source.Events)
            {
                _sources.Add(type, source);
                IncludedEventTypes.Add(type);
            }
        }
    }

    // Inline, Marten hands over every event of the session, the included types only narrow a rebuild
    public override async ValueTask ApplyAsync(
        IDocumentOperations operations, IEvent e, CancellationToken cancellation)
    {
        if (!_sources.TryGetValue(e.EventType, out var source)) return;

        var note = await source.DescribeAsync(e, operations, cancellation);
        var entry = new AuditEntry(
            Id: e.Id,
            At: InMicroseconds(e.Timestamp),
            Actor: e.UserName,
            Area: source.Area,
            Action: note.Action,
            Changes: note.Changes);

        operations.Store(entry);
    }

    // As exact as Postgres compares, or paging by time would skip or repeat an entry
    private static DateTimeOffset InMicroseconds(DateTimeOffset time) =>
        time.AddTicks(-(time.Ticks % TimeSpan.TicksPerMicrosecond));
}
