using Crawlstone.Engine.Features.Fetching.Http;

namespace Crawlstone.Engine.Features.Fetching.Browsing;

// The caller's named site, with or without www as for a crawl: actions type and headers go only there
internal sealed class NamedSite(Uri url)
{
    private const string Www = "www.";

    private readonly Uri _url = WithoutWww(url);

    public bool Covers(string address) => Uri.TryCreate(address, UriKind.Absolute, out var other) && Covers(other);

    public bool Covers(Uri other) => Origins.KeepsHeaders(_url, WithoutWww(other));

    private static Uri WithoutWww(Uri url)
    {
        var host = url.IdnHost;
        if (host.Length <= Www.Length || !host.StartsWith(Www, StringComparison.OrdinalIgnoreCase)) return url;

        var builder = new UriBuilder(url)
        {
            Host = host[Www.Length..]
        };

        return builder.Uri;
    }
}
