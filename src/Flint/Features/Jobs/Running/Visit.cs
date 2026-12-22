namespace Flint.Features.Jobs.Running;

/// <summary>
/// What a job holds while it asks a site for something, given back at the latest when it is disposed. Until then it
/// counts as a start of its page.
/// </summary>
internal sealed class Visit(Guid pageId, PageStarts starts) : IAsyncDisposable
{
    private bool _isCounted;

    public IDisposable? Alone { private get; set; }

    public IDisposable? Turn { private get; set; }

    public bool HasTurn => Turn is not null;

    public IDisposable? Share { private get; set; }

    public IDisposable? Slot { private get; set; }

    public async Task CountAsync(CancellationToken cancellationToken)
    {
        await starts.CountAsync(pageId, cancellationToken);
        _isCounted = true;
    }

    /// <summary>The end of the page is saved, which set its starts back.</summary>
    public void Settle() => _isCounted = false;

    /// <summary>Lets the next page have the host, while this one goes on with what it got there.</summary>
    public void LeaveHost()
    {
        Turn?.Dispose();
        Share?.Dispose();
    }

    public async ValueTask DisposeAsync()
    {
        if (_isCounted) await starts.UndoAsync(pageId);
        _isCounted = false;

        LeaveHost();
        Slot?.Dispose();
        Alone?.Dispose();
    }
}
