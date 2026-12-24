using Microsoft.Extensions.AI;

namespace Crawlstone.Engine.Features.Extraction.Models;

/// <summary>The client in use, and what was learned about its provider.</summary>
internal sealed class ModelConnection(ModelAddress address, IChatClient client, TimeProvider time)
{
    // One odd schema right after the start may have been to blame, so a refusal is not for good
    private static readonly TimeSpan RefusalLifetime = TimeSpan.FromHours(1);

    private volatile bool _hasTakenSchemas;

    private long _refusedAt;

    public ModelAddress Address { get; } = address;

    public IChatClient Client { get; } = client;

    public bool RefusesSchemas =>
        Interlocked.Read(ref _refusedAt) is > 0 and var refusedAt
        && time.GetElapsedTime(refusedAt) < RefusalLifetime;

    public void SchemaTaken()
    {
        _hasTakenSchemas = true;
        Interlocked.Exchange(ref _refusedAt, 0);
    }

    /// <summary>Counts only for a provider that never took one: another refuses this schema, not all of them.</summary>
    public void SchemaRefused()
    {
        if (!_hasTakenSchemas) Interlocked.Exchange(ref _refusedAt, time.GetTimestamp());
    }
}
