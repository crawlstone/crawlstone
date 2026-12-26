namespace Crawlstone.Engine.Features.Jobs;

/// <summary>
/// Remembers a start for a while, so that a repeated request gets the job it already started.
/// </summary>
public sealed record JobStartFingerprint
{
    /// <summary>
    /// The hash of the caller, the kind of job and the idempotency key.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// The hash of the request, which a repeat must match.
    /// </summary>
    public required string BodyHash { get; init; }

    /// <summary>
    /// The job the start made.
    /// </summary>
    public required Guid JobId { get; init; }

    /// <summary>
    /// When the start is forgotten.
    /// </summary>
    public required DateTimeOffset ExpiresAt { get; init; }
}
