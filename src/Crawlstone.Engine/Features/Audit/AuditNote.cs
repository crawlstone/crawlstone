namespace Crawlstone.Engine.Features.Audit;

/// <summary>
/// What an event means to the audit log.
/// </summary>
/// <param name="Action">The predicate of a sentence the actor starts, such as <c>rotated the key Outreach</c>.</param>
/// <param name="Changes">The values the event changed.</param>
public sealed record AuditNote(string Action, IReadOnlyList<AuditChange> Changes);
