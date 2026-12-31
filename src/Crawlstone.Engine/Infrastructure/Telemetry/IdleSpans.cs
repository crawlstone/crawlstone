using OpenTelemetry;

namespace Crawlstone.Engine.Infrastructure.Telemetry;

/// <summary>
/// Keeps the traces of an idle Crawlstone from the exporters: the queries that look for work, several a second.
/// A query below a request, a message or a job stays.
/// </summary>
public sealed class IdleSpans : BaseProcessor<System.Diagnostics.Activity>
{
    private static readonly string[] DatabaseSources = ["Npgsql", "Marten"];

    // Exporters take recorded spans only
    public override void OnEnd(System.Diagnostics.Activity data)
    {
        if (IsIdle(data)) data.ActivityTraceFlags &= ~System.Diagnostics.ActivityTraceFlags.Recorded;
    }

    // Work that came from elsewhere has the id of a parent, though none in this process
    private static bool IsIdle(System.Diagnostics.Activity span)
    {
        if (!IsQuery(span)) return false;

        var root = span;
        while (root.Parent is { } parent) root = parent;

        return root.ParentId is null && IsQuery(root);
    }

    private static bool IsQuery(System.Diagnostics.Activity span) => DatabaseSources.Contains(span.Source.Name);
}
