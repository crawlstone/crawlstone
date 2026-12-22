namespace Flint.Features.Mapping.Discovery;

/// <summary>What one map takes of the room for addresses, given back when it ends.</summary>
internal sealed class AddressShare(AddressRoom room, long most) : IDisposable
{
    // In characters: a hundred thousand addresses of a common length take a third of it
    private const long Most = 25_000_000;

    private readonly CancellationTokenSource _ending = new();

    private long _taken;

    public AddressShare(AddressRoom room) : this(room, Most)
    {
    }

    /// <summary>Cancelled once no room is left, so that nothing more is read.</summary>
    public CancellationToken Used => _ending.Token;

    public bool IsUsed => _ending.IsCancellationRequested;

    public bool TryTake(Uri url)
    {
        var length = url.AbsoluteUri.Length;
        if (IsUsed) return false;

        // The places a site is looked for in are read side by side
        var isTaken = room.TryTake(length);
        var isWithin = isTaken && Interlocked.Add(ref _taken, length) <= most;
        if (!isWithin) _ending.Cancel();

        return isTaken;
    }

    public void Dispose()
    {
        room.Release(Interlocked.Read(ref _taken));
        _ending.Dispose();
    }
}
