using Crawlstone.Engine.Infrastructure.Urls;
using Crawlstone.Engine.Map.Requests;

namespace Crawlstone.Engine.Map.Discovery;

// Which addresses belong to the site, the one it has moved to included
internal sealed class MapScope(MapRequest request)
{
    private readonly List<SiteRoot> _roots = [RootAt(request.Url)];

    public bool Covers(Uri url) => _roots.Exists(root => root.Covers(url, request.IncludeSubdomains));

    // The site also is where its start page led to
    public void Add(Uri landedAt) => _roots.Add(RootAt(landedAt));

    // The pages among them, as the map writes them
    public IEnumerable<Uri> Admit(IEnumerable<Uri> urls) =>
        urls
            .Where(LinkRules.IsPage)
            .Select(AddressOf)
            .Where(Covers);

    public Uri AddressOf(Uri url) => MapAddress.Of(url, request.IgnoreQueryParameters);

    // Written like the pages it is compared with
    private static SiteRoot RootAt(Uri url) => new(PageAddress.Of(url));
}
