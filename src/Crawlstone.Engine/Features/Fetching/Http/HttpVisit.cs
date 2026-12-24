namespace Crawlstone.Engine.Features.Fetching.Http;

/// <summary>One GET, or a chain of them once followed.</summary>
internal sealed record HttpVisit(Uri Url, Egress Egress, BodyLimit Limit)
{
    // The caller's own, sent over the browser's
    public IReadOnlyDictionary<string, string> Headers { get; init; } = new Dictionary<string, string>();

    public IReadOnlyList<string> Languages { get; init; } = [];

    public bool SkipTls { get; init; }

    public FetchPurpose Purpose { get; init; }

    /// <summary>The proxy that takes the request itself, whose answers look like those of the site.</summary>
    public EgressProxy? Carrier =>
        Egress.Proxy is { } proxy && proxy.Carries(Url)
            ? proxy
            : null;

    /// <summary>The same visit at the target of a redirect; the caller's own headers stay with their origin.</summary>
    public HttpVisit RedirectedTo(Uri target) =>
        this with
        {
            Url = target,
            Headers = Origins.KeepsHeaders(Url, target) ? Headers : RequestHeaders.ForStrangers(Headers)
        };
}
