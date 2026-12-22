using Flint.Features.Scraping;

namespace Flint.Tests.Features.Jobs.Support;

// Pages that come once the gate opens, and a signal when enough of them are asked for
public sealed class HeldPages(int expected)
{
    private readonly TaskCompletionSource _gate = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly TaskCompletionSource _arrived = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly TaskCompletionSource _left = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private int _count;

    private int _cancelled;

    public Task Arrived => _arrived.Task;

    // Every one of them was cancelled
    public Task Left => _left.Task;

    public void Open() => _gate.TrySetResult();

    public async Task<ScrapeResult> AnswerAsync(ScrapeRequest request, CancellationToken cancellationToken)
    {
        if (Interlocked.Increment(ref _count) == expected) _arrived.TrySetResult();

        try
        {
            await _gate.Task.WaitAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            if (Interlocked.Increment(ref _cancelled) == expected) _left.TrySetResult();
            throw;
        }

        return ScriptedSite.PageOf(request.Url);
    }
}
