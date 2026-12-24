namespace Crawlstone.Engine.Features.Audit;

/// <summary>
/// What an event means, as the predicate of its sentence, such as "rotated the key Outreach": the page puts the actor
/// before it.
/// </summary>
public sealed record AuditNote(string Action, IReadOnlyList<AuditChange> Changes);
