namespace Crawlstone.Engine.Features.Fetching.Ladder;

/// <summary>
/// The way of fetching, such as a browser, that a host needed when a cheaper one did not get its page.
/// </summary>
public sealed record HostProfile
{
    /// <summary>
    /// The host's name.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Where a fetch at this host starts.
    /// </summary>
    public required FetchRung Rung { get; init; }

    /// <summary>
    /// When the host is forgotten.
    /// </summary>
    public required DateTimeOffset Until { get; init; }
}
