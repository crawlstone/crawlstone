using Crawlstone.Engine.Infrastructure.Urls;
using Crawlstone.Engine.Search.Providers;
using Crawlstone.Engine.Search.Requests;

namespace Crawlstone.Engine.Search.Pipeline;

// The hits of one source over its pages: cleaned, filtered by domain, each once, to the limit
internal sealed class HitCollector(SearchRequest request, SearchSource source)
{
    private const int MaxUrlLength = 4_096;

    private const int MaxTitleLength = 500;

    private const int MaxDescriptionLength = 2_000;

    private readonly List<ProviderHit> _hits = [];

    private readonly HashSet<string> _seen = new(StringComparer.Ordinal);

    public IReadOnlyList<ProviderHit> Hits => _hits;

    public bool IsFull => _hits.Count >= request.Limit;

    // Takes what a page brought and tells how many of them are new
    public int Add(IReadOnlyList<ProviderHit> found)
    {
        var before = _hits.Count;

        foreach (var hit in found)
        {
            if (IsFull) break;

            Add(hit);
        }

        return _hits.Count - before;
    }

    private void Add(ProviderHit hit)
    {
        if (WebAddressOf(hit.Url) is not { } url) return;

        if (!Domains.Allows(url, request.IncludeDomains, request.ExcludeDomains)) return;

        var image = WebAddressOf(hit.ImageUrl)?.AbsoluteUri;
        var isImages = source is SearchSource.Images;
        if (isImages && image is null) return;

        // Two pages may show one image, and one page many
        var key = isImages
            ? image!
            : UrlNormalizer.SamePageKey(url);
        if (!_seen.Add(key)) return;

        var cleaned = hit with
        {
            Url = ShownAddress.Of(url),
            Title = HitText.Of(hit.Title, MaxTitleLength) ?? "",
            Description = HitText.Of(hit.Description, MaxDescriptionLength),
            Date = HitDate.Of(hit.Date),
            ImageUrl = image
        };

        _hits.Add(cleaned);
    }

    // No `data:` or `javascript:` address, and none that carries a password
    private static Uri? WebAddressOf(string? text)
    {
        var isAddress = Uri.TryCreate(text, UriKind.Absolute, out var url)
            && (url.Scheme == Uri.UriSchemeHttp || url.Scheme == Uri.UriSchemeHttps)
            && url.HasReadableHost
            && url.UserInfo.Length == 0
            && url.AbsoluteUri.Length <= MaxUrlLength
            && HasHost(url);

        return isAddress
            ? url
            : null;
    }

    // Uri takes hosts that no domain can have, and fails only once this one is read
    private static bool HasHost(Uri url)
    {
        try
        {
            return url.IdnHost.Length > 0;
        }
        catch (UriFormatException)
        {
            return false;
        }
    }
}
