namespace Crawlstone.Engine.Features.Fetching.Ladder;

/// <summary>The rung a host needed when a cheaper one did not get its page.</summary>
public sealed record HostProfile
{
    /// <summary>The host's name.</summary>
    public required string Id { get; init; }

    public required FetchRung Rung { get; init; }

    public required DateTimeOffset Until { get; init; }
}
