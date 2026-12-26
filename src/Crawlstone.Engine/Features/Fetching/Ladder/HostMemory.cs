namespace Crawlstone.Engine.Features.Fetching.Ladder;

// Start is the remembered rung; now and then it is the first one, to learn whether it works again
internal sealed record HostMemory(bool IsKnown, FetchRung? Start)
{
    public static HostMemory None { get; } = new(false, null);
}
