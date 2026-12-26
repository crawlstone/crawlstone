namespace Crawlstone.Engine.Features.Jobs.Running;

// A scrape may give back its part while whoever began the visit disposes it
internal sealed class Visit(Guid pageId, PageStarts starts) : IAsyncDisposable
{
    private readonly Lock _leaving = new();

    private bool _isCounted;

    private Task? _undo;

    public IDisposable? Alone { private get; set; }

    public HostTurn.Held? Turn { private get; set; }

    public bool HasTurn => Turn is not null;

    public IDisposable? Share { private get; set; }

    public IDisposable? Slot { private get; set; }

    // For a page a language model is to read; kept until that begins, long after the rest
    public IDisposable? Room { private get; set; }

    public bool HasRoom => Room is not null;

    public async Task CountAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Not cancelled any more: cut off as it commits, the start would count and nobody would take it back
        await starts.CountAsync(pageId, CancellationToken.None);
        _isCounted = true;
    }

    // The end of the page is saved, which set its starts back
    public void Settle()
    {
        lock (_leaving)
        {
            _isCounted = false;
        }
    }

    // Lets the next page have the host, while this one goes on with what it got there
    public void LeaveHost()
    {
        Turn?.Dispose();
        Share?.Dispose();
    }

    // The same for one that asked it for nothing after all
    public void LeaveHostUnused() => Turn?.ReturnUnused();

    // Gives back all that another page needs, as nothing is asked of a site any more
    public async Task LeaveSiteAsync()
    {
        await UndoCountAsync();

        LeaveHost();
        Slot?.Dispose();
        Alone?.Dispose();
    }

    public void LeaveRoom() => Room?.Dispose();

    // Whoever comes second waits too: the page's end sets its starts back, and an undo after that is one too many
    private Task UndoCountAsync()
    {
        lock (_leaving)
        {
            if (!_isCounted) return _undo ?? Task.CompletedTask;

            _isCounted = false;
            return _undo = starts.UndoAsync(pageId);
        }
    }

    public async ValueTask DisposeAsync()
    {
        await LeaveSiteAsync();
        LeaveRoom();
    }
}
