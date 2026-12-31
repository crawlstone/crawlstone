namespace Crawlstone.Engine.Fetch.Chrome;

// Lets in as many as there may be pages at once: next comes who holds the fewest, and of those the longest waiting
internal sealed class PagePlaces(Func<int> capacity)
{
    private readonly Lock _lock = new();

    private readonly LinkedList<Waiter> _waiting = [];

    // Only owners that hold a place
    private readonly Dictionary<Guid, int> _held = [];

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

    // The owner is the key of the caller, empty for all without one
    public async Task EnterAsync(CancellationToken cancellationToken, Guid owner = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Continues elsewhere, since it is completed under the lock
        var waiter = new Waiter(owner, new(TaskCreationOptions.RunContinuationsAsynchronously));
        lock (_lock)
        {
            _waiting.AddLast(waiter);
            Admit();
        }

        await using var registration = cancellationToken.Register(() => GiveUp(waiter, cancellationToken));
        await waiter.Turn.Task;
    }

    public void Leave(Guid owner = default)
    {
        lock (_lock)
        {
            _taken--;
            if (--_held[owner] == 0) _held.Remove(owner);
            Admit();
        }
    }

    // For a capacity that has grown
    public void Refresh()
    {
        lock (_lock) Admit();
    }

    // One that was let in at the same moment keeps its place and gives it back itself
    private void GiveUp(Waiter waiter, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            if (_waiting.Remove(waiter)) waiter.Turn.SetCanceled(cancellationToken);
        }
    }

    private void Admit()
    {
        while (_waiting.Count > 0 && _taken < capacity())
        {
            // The first of equals, which is the longest waiting
            var next = _waiting.MinBy(waiter => HeldBy(waiter.Owner))!;

            _taken++;
            _held[next.Owner] = HeldBy(next.Owner) + 1;
            _waiting.Remove(next);
            next.Turn.SetResult();
        }
    }

    private int HeldBy(Guid owner) => _held.GetValueOrDefault(owner);

    private sealed class Waiter(Guid owner, TaskCompletionSource turn)
    {
        public Guid Owner => owner;

        public TaskCompletionSource Turn => turn;
    }
}
