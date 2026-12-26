namespace Crawlstone.Engine.Features.Audit;

/// <summary>
/// One audited event in the audit log.
/// </summary>
/// <param name="Id">The id of the event.</param>
/// <param name="At">When the event happened, to the microsecond.</param>
/// <param name="Actor">Who did it, <c>null</c> when nobody is named.</param>
/// <param name="Area">The area of the product, such as <c>Settings</c>.</param>
/// <param name="Action">What was done, as the predicate of a sentence that starts with the actor.</param>
/// <param name="Changes">The values that changed; no secret, not even encrypted, gets in.</param>
public sealed record AuditEntry(
    Guid Id,
    DateTimeOffset At,
    string? Actor,
    string Area,
    string Action,
    IReadOnlyList<AuditChange> Changes
)
{
    /// <summary>
    /// The actor the page names for an entry without one.
    /// </summary>
    public const string Crawlstone = "Crawlstone";
}
