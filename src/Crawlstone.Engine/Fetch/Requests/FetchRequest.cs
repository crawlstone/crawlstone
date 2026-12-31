using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Outbound;

namespace Crawlstone.Engine.Fetch.Requests;

/// <summary>
/// A page to fetch and how to ask for it.
/// </summary>
/// <param name="Url">Address of the page.</param>
/// <param name="Needs">What is to be done with the page.</param>
/// <param name="Headers">The caller's own request headers.</param>
/// <param name="SkipTls">Whether the site's certificate goes unchecked.</param>
/// <param name="Proxy">Whether a proxy of the pool is used.</param>
/// <param name="Country">Country the proxy should be in, or <c>null</c> for any.</param>
/// <param name="Languages">Languages the page is asked for, empty for the default of the settings.</param>
/// <param name="Timeout">How long the whole fetch may take.</param>
/// <param name="Purpose">What the fetch is for.</param>
public sealed record FetchRequest(
    Uri Url,
    FetchNeeds Needs,
    IReadOnlyDictionary<string, string> Headers,
    bool SkipTls,
    ProxyUse Proxy,
    string? Country,
    IReadOnlyList<string> Languages,
    TimeSpan Timeout,
    FetchPurpose Purpose)
{
    /// <summary>
    /// How far the actions came; every copy of the request shares it.
    /// </summary>
    public ActionProgress Progress { get; init; } = new();

    /// <summary>
    /// Counts what the fetch moves through proxies; every copy of the request shares it.
    /// </summary>
    public ProxyTraffic Traffic { get; init; } = new();

    /// <summary>
    /// The key it is for, empty without one; Chrome's places are shared out among them.
    /// </summary>
    public Guid Owner { get; init; }

    /// <summary>
    /// Whether a file that is neither a page nor a document is fetched too, such as an image.
    /// </summary>
    public bool TakesFiles { get; init; }
}
