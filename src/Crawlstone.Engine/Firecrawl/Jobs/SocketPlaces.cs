namespace Crawlstone.Engine.Firecrawl.Jobs;

// How many sockets each key holds open on this instance
internal sealed class SocketPlaces
{
    // Each asks the database once a second
    public const int MostPerKey = 10;

    private readonly Lock _changing = new();

    private readonly Dictionary<Guid, int> _taken = [];

    // Whether the key got one more, which `Leave` gives back
    public bool TryEnter(Guid keyId)
    {
        lock (_changing)
        {
            var taken = _taken.GetValueOrDefault(keyId);
            if (taken >= MostPerKey) return false;

            _taken[keyId] = taken + 1;
            return true;
        }
    }

    public void Leave(Guid keyId)
    {
        lock (_changing)
        {
            if (_taken[keyId] == 1) _taken.Remove(keyId);
            else _taken[keyId]--;
        }
    }
}
