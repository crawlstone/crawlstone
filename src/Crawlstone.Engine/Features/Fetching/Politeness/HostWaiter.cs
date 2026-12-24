namespace Crawlstone.Engine.Features.Fetching.Politeness;

internal sealed class HostWaiter(TimeSpan delay)
{
    public TimeSpan Delay { get; } = delay;

    // Continues elsewhere, since the gate completes it while it holds its lock
    public TaskCompletionSource<HostSlot> Entry { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
}
