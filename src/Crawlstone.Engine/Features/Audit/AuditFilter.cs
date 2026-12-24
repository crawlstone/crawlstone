namespace Crawlstone.Engine.Features.Audit;

/// <summary>Which entries to list; what is null doesn't narrow them. `Until` is exclusive.</summary>
/// <remarks>The actor `Crawlstone` also finds the entries that name nobody.</remarks>
public sealed record AuditFilter
{
    public string? Actor { get; init; }

    public string? Area { get; init; }

    public DateTimeOffset? From { get; init; }

    public DateTimeOffset? Until { get; init; }
}
