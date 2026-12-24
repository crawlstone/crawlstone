namespace Crawlstone.Engine.Features.Extraction.Places;

/// <summary>Some places, each held by one at a time; whoever finds none waits, the longest waiting first.</summary>
internal sealed class PlaceQueue(int most)
{
    private readonly Lock _changing = new();

    // Whoever is in it has neither a place nor been cancelled
    private readonly LinkedList<TaskCompletionSource> _waiting = [];

    private int _most = most;

    private int _held;

    public int Held
    {
        get
        {
            lock (_changing)
            {
                return _held;
            }
        }
    }

    public int Waiting
    {
        get
        {
            lock (_changing)
            {
                return _waiting.Count;
            }
        }
    }

    /// <summary>Waits for a place, and holds it until the result is disposed.</summary>
    public async Task<IDisposable> EnterAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Continues elsewhere, so no caller's code runs under the lock
        var turn = new LinkedListNode<TaskCompletionSource>(
            new(TaskCreationOptions.RunContinuationsAsynchronously));

        lock (_changing)
        {
            _waiting.AddLast(turn);
            Admit();
        }

        await using var cancelling = cancellationToken.Register(() => Withdraw(turn, cancellationToken));
        await turn.Value.Task;

        return new Place(this);
    }

    /// <summary>A place if one is free right now, else null.</summary>
    public IDisposable? TryEnter()
    {
        lock (_changing)
        {
            if (_held >= _most) return null;

            _held++;
        }

        return new Place(this);
    }

    /// <summary>A place on top of the others when none is free, for who must not wait.</summary>
    public IDisposable EnterAnyway()
    {
        lock (_changing)
        {
            _held++;
        }

        return new Place(this);
    }

    /// <summary>Whoever has a place keeps it, also when there are fewer from now on.</summary>
    public void Resize(int most)
    {
        lock (_changing)
        {
            _most = most;
            Admit();
        }
    }

    // Who has a place by now keeps it; who is still in the queue leaves it
    private void Withdraw(LinkedListNode<TaskCompletionSource> turn, CancellationToken cancellationToken)
    {
        lock (_changing)
        {
            if (turn.List is null) return;

            _waiting.Remove(turn);
        }

        turn.Value.TrySetCanceled(cancellationToken);
    }

    private void Release()
    {
        lock (_changing)
        {
            _held--;
            Admit();
        }
    }

    // Under the lock
    private void Admit()
    {
        while (_held < _most && _waiting.First is { } next)
        {
            _waiting.RemoveFirst();
            _held++;
            next.Value.SetResult();
        }
    }

    private sealed class Place(PlaceQueue queue) : IDisposable
    {
        private int _released;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _released, 1) == 0) queue.Release();
        }
    }
}
