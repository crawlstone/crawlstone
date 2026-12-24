namespace Crawlstone.Engine.Features.Mapping.Discovery;

/// <summary>
/// What one map takes of the room for addresses, given back when it ends. The steps that run side by side must not
/// take at the same time.
/// </summary>
internal sealed class AddressShare(AddressRoom room, long most) : IDisposable
{
    // In characters: a hundred thousand addresses of a common length take half of it
    private const long Most = 40_000_000;

    // What a link takes besides its address, as so many characters more
    private const int Link = 100;

    private readonly CancellationTokenSource _ending = new();

    private readonly HashSet<string> _keys = new(StringComparer.Ordinal);

    private long _taken;

    public AddressShare(AddressRoom room) : this(room, Most)
    {
    }

    /// <summary>Cancelled once no room is left, so that nothing more is read.</summary>
    public CancellationToken Used => _ending.Token;

    public bool IsUsed => _ending.IsCancellationRequested;

    /// <summary>Whether it was the other maps that left no room.</summary>
    public bool IsCrowdedOut { get; private set; }

    /// <summary>A page that is known already takes nothing: what else is found of it may tell its title.</summary>
    public bool TryTake(string key, Uri url)
    {
        if (_keys.Contains(key)) return true;
        if (IsUsed) return false;

        var size = url.AbsoluteUri.Length + Link;
        if (_taken + size > most) return End();

        if (!room.TryTake(size))
        {
            IsCrowdedOut = true;
            return End();
        }

        _taken += size;
        return _keys.Add(key);
    }

    private bool End()
    {
        _ending.Cancel();
        return false;
    }

    public void Dispose()
    {
        room.Release(_taken);
        _ending.Dispose();
    }
}
