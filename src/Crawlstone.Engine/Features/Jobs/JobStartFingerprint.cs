namespace Crawlstone.Engine.Features.Jobs;

/// <summary>Remembers a start for a while, so that a repeated request gets the job it already started.</summary>
public sealed record JobStartFingerprint
{
    // The hash of who started what under which idempotency key
    public required string Id { get; init; }

    public required string BodyHash { get; init; }

    public required Guid JobId { get; init; }

    public required DateTimeOffset ExpiresAt { get; init; }
}
