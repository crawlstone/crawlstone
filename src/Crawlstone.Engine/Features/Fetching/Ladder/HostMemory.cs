namespace Crawlstone.Engine.Features.Fetching.Ladder;

/// <summary>Whether a host has a rung remembered, and where to start. Now and then that is the first rung.</summary>
internal sealed record HostMemory(bool IsKnown, FetchRung? Start)
{
    public static HostMemory None { get; } = new(false, null);
}
