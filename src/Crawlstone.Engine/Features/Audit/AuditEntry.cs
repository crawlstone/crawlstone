namespace Crawlstone.Engine.Features.Audit;

/// <summary>One audited event, its id the event's. No secret, not even encrypted, reaches it.</summary>
public sealed record AuditEntry(
    Guid Id,
    DateTimeOffset At,
    string? Actor,
    string Area,
    string Action,
    IReadOnlyList<AuditChange> Changes
)
{
    /// <summary>Who did what nobody is named for.</summary>
    public const string Crawlstone = "Crawlstone";
}
