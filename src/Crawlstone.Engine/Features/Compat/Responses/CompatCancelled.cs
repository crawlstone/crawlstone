namespace Crawlstone.Engine.Features.Compat.Responses;

/// <summary>
/// The answer to a cancelled job.
/// </summary>
public sealed record CompatCancelled
{
    /// <summary>
    /// Whether the request succeeded; always <c>true</c>, since a failure has another shape.
    /// </summary>
    public bool Success => true;

    /// <summary>
    /// The state of the job, always <c>cancelled</c>.
    /// </summary>
    public string Status => "cancelled";
}
