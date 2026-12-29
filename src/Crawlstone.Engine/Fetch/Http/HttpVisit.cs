using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Requests;

namespace Crawlstone.Engine.Fetch.Http;

// One GET, or a chain of them once followed
internal sealed record HttpVisit(Uri Url, Egress Egress, BodyLimit Limit)
{
    // The caller's own, sent over the browser's
    public IReadOnlyDictionary<string, string> Headers { get; init; } = new Dictionary<string, string>();

    public IReadOnlyList<string> Languages { get; init; } = [];

    public bool SkipTls { get; init; }

    public FetchPurpose Purpose { get; init; }

    // Whether an image or an archive is taken too, which else is refused before its body
    public bool TakesFiles { get; init; }

    public ProxyTraffic Traffic { get; init; } = new();

    // The proxy that takes the request itself, whose answers look like those of the site
    public EgressProxy? Carrier =>
        Egress.Proxy is { } proxy && proxy.Carries(Url)
            ? proxy
            : null;

    // The same visit at the target of a redirect; the caller's own headers stay with their origin
    public HttpVisit RedirectedTo(Uri target) =>
        this with
        {
            Url = target,
            Headers = Origins.KeepsHeaders(Url, target) ? Headers : RequestHeaders.ForStrangers(Headers)
        };
}
