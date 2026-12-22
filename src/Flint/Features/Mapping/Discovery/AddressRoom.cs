namespace Flint.Features.Mapping.Discovery;

/// <summary>
/// The room all maps together have for addresses, so that sites with long ones can't fill the memory. A map that waits
/// for a slow site keeps none of it from the others.
/// </summary>
internal sealed class AddressRoom(long most)
{
    // In characters. About 400 MB, as an address takes four bytes of memory for each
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
