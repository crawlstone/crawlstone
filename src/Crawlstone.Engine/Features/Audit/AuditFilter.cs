namespace Crawlstone.Engine.Features.Audit;

/// <summary>
/// Which audit entries to list; a property that is <c>null</c> narrows nothing.
/// </summary>
public sealed record AuditFilter
{
    /// <summary>
    /// Only entries of this actor.
    /// <c>Crawlstone</c> also finds the entries that name nobody.
    /// </summary>
    public string? Actor { get; init; }

    /// <summary>
    /// Only entries of this area.
    /// </summary>
    public string? Area { get; init; }

    /// <summary>
    /// Only entries at or after this moment.
    /// </summary>
    public DateTimeOffset? From { get; init; }

    /// <summary>
    /// Only entries before this moment.
    /// </summary>
    public DateTimeOffset? Until { get; init; }
}
