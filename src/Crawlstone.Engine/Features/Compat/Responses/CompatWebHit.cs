namespace Crawlstone.Engine.Features.Compat.Responses;

/// <summary>
/// A web page a search found.
/// </summary>
public sealed record CompatWebHit : CompatPageHit
{
    /// <summary>
    /// The text the provider shows under the title, <c>null</c> when it told none.
    /// </summary>
    public string? Description { get; init; }
}
