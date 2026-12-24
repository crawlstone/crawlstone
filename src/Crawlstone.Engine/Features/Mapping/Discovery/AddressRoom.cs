namespace Crawlstone.Engine.Features.Mapping.Discovery;

/// <summary>
/// The room all maps together have for addresses, so that sites with long ones can't fill the memory. A map that waits
/// for a slow site keeps from the others only what it has found.
/// </summary>
internal sealed class AddressRoom(long most)
{
    // In characters. Some 600 MB, as an address, its key and their copies take six bytes for each
    private const long Most = 100_000_000;

    private long _taken;

    public AddressRoom() : this(Most)
    {
    }

    public bool TryTake(int characters)
    {
        if (Interlocked.Add(ref _taken, characters) <= most) return true;

        Release(characters);
        return false;
    }

    public void Release(long characters) => Interlocked.Add(ref _taken, -characters);
}
