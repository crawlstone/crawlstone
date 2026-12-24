namespace Crawlstone.Engine.Features.Fetching.Browsing;

/// <summary>Lets in as many as there may be pages at once, first come first served.</summary>
internal sealed class PagePlaces(Func<int> capacity)
{
    private readonly Lock _lock = new();

    private readonly LinkedList<TaskCompletionSource> _waiting = [];

    private int _taken;

    public int Taken
    {
        get
        {
            lock (_lock) return _taken;
        }
    }

    public int Waiting
    {
        get
        {
            lock (_lock) return _waiting.Count;
        }
    }

    public async Task EnterAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Continues elsewhere, since it is completed under the lock
        var waiter = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (_lock)
        {
            _waiting.AddLast(waiter);
            Admit();
        }

        await using var registration = cancellationToken.Register(() => GiveUp(waiter, cancellationToken));
        await waiter.Task;
    }

    public void Leave()
    {
        lock (_lock)
        {
            _taken--;
            Admit();
        }
    }

    /// <summary>For a capacity that has grown.</summary>
    public void Refresh()
    {
        lock (_lock) Admit();
    }

    // One that was let in at the same moment keeps its place and gives it back itself
    private void GiveUp(TaskCompletionSource waiter, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            if (_waiting.Remove(waiter)) waiter.SetCanceled(cancellationToken);
        }
    }

    private void Admit()
    {
        while (_waiting.First is { } first && _taken < capacity())
        {
            _taken++;
            _waiting.RemoveFirst();
            first.Value.SetResult();
        }
    }
}
