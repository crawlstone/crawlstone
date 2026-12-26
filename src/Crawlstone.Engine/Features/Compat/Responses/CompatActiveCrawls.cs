namespace Crawlstone.Engine.Features.Compat.Responses;

/// <summary>
/// The crawls of the calling key that run.
/// </summary>
/// <param name="Crawls">The running crawls.</param>
public sealed record CompatActiveCrawls(IReadOnlyList<CompatActiveCrawl> Crawls)
{
    /// <summary>
    /// Whether the request succeeded; always <c>true</c>, since a failure has another shape.
    /// </summary>
    public bool Success => true;
}
