using Crawlstone.Engine.Map.Results;

namespace Crawlstone.Engine.Map.Discovery;

// Every page once, where it was found first, with what the other places know about it
internal sealed class LinkCollection
{
    private readonly Dictionary<string, int> _places = new(StringComparer.Ordinal);

    private readonly List<MapLink> _links = [];

    public IReadOnlyList<MapLink> Links => _links;

    public void Add(FoundLink found)
    {
        var (key, link) = found;

        if (_places.TryAdd(key, _links.Count))
        {
            _links.Add(link);
            return;
        }

        var place = _places[key];
        _links[place] = Completed(_links[place], link);
    }

    private static MapLink Completed(MapLink known, MapLink other) =>
        known with
        {
            Title = known.Title ?? other.Title,
            Description = known.Description ?? other.Description,
            LastModified = known.LastModified ?? other.LastModified
        };
}
