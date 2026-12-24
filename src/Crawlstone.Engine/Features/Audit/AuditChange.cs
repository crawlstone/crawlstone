namespace Crawlstone.Engine.Features.Audit;

/// <summary>A value that changed; a secret has neither, only that it changed.</summary>
public sealed record AuditChange(string Label, string? Old, string? New, bool IsSecret = false);
