using Crawlstone.Engine.Map.Results;

namespace Crawlstone.Engine.Map.Discovery;

// A link with the key that tells its page from others; long addresses take their time to make one
internal sealed record FoundLink(string Key, MapLink Link)
{
    public FoundLink(MapLink link) : this(MapAddress.KeyOf(link.Url), link)
    {
    }
}
