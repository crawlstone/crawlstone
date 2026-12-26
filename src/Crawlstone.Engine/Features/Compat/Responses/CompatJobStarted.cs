namespace Crawlstone.Engine.Features.Compat.Responses;

/// <summary>
/// A job that was started.
/// </summary>
/// <param name="Id">Unique identifier of the job.</param>
/// <param name="Url">The address that tells how the job is doing.</param>
/// <param name="InvalidURLs">
/// The addresses a batch left out because they are no addresses, <c>null</c> unless it was told to ignore them.
/// </param>
/// <param name="Warning">What the caller should know about the start, <c>null</c> when nothing.</param>
public sealed record CompatJobStarted(
    Guid Id,
    string Url,
    IReadOnlyList<string>? InvalidURLs,
    string? Warning
)
{
    /// <summary>
    /// Whether the request succeeded; always <c>true</c>, since a failure has another shape.
    /// </summary>
    public bool Success => true;
}
