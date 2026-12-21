namespace Flint.Features.Audit;

/// <summary>Which entries to list; what is null doesn't narrow them. `Until` is exclusive.</summary>
public sealed record AuditFilter
{
    public string? Actor { get; init; }

    public string? Area { get; init; }

    public DateTimeOffset? From { get; init; }

    public DateTimeOffset? Until { get; init; }
}
