namespace Crawlstone.Engine.Extraction.Places;

// The part of some places that each owner of a model can hold. Its next ones wait here, not in everybody's line
internal sealed class OwnerQueues(int all)
{
    // So a few owners of slow models leave the others most of the places
    private const int PartsOfAll = 8;

    private readonly Lock _adding = new();

    // One stays for each owner that has asked a model, a few hundred bytes
    private readonly Dictionary<string, PlaceQueue> _queues = [];

    private int _most = PartOf(all);

    public int Most => Volatile.Read(ref _most);

    public PlaceQueue Of(string owner)
    {
        lock (_adding)
        {
            if (_queues.TryGetValue(owner, out var queue)) return queue;

            return _queues[owner] = new PlaceQueue(_most);
        }
    }

    public void Resize(int all)
    {
        lock (_adding)
        {
            _most = PartOf(all);
            foreach (var queue in _queues.Values) queue.Resize(_most);
        }
    }

    private static int PartOf(int all) => Math.Max(1, all / PartsOfAll);
}
