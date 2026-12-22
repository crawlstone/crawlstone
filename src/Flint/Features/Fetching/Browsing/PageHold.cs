namespace Flint.Features.Fetching.Browsing;

/// <summary>For as long as it lasts, the page stays on the caller's site.</summary>
internal sealed class PageHold : IDisposable
{
    private readonly TaskCompletionSource _ended = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task Ended => _ended.Task;

    public void Dispose() => _ended.TrySetResult();
}
