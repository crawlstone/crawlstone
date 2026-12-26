namespace Crawlstone.Engine.Features.Audit;

/// <summary>
/// A value that changed.
/// </summary>
/// <param name="Label">What changed, as a member reads it.</param>
/// <param name="Old">The value before, <c>null</c> when there was none and for a secret.</param>
/// <param name="New">The value after, <c>null</c> when there is none and for a secret.</param>
/// <param name="IsSecret">Whether the value is a secret, of which only the change is told.</param>
public sealed record AuditChange(string Label, string? Old, string? New, bool IsSecret = false);
