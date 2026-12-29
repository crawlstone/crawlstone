using System.Text.Json.Serialization;
using Crawlstone.Engine.Fetch.Outbound;

namespace Crawlstone.Engine.Fetch.Requests;

/// <summary>
/// How a page is requested.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record RequestOptions
{
    /// <summary>
    /// Extra request headers.
    /// </summary>
    public IReadOnlyDictionary<string, string> Headers { get; init; } = new Dictionary<string, string>();

    /// <summary>
    /// How long the request may take, in milliseconds.
    /// </summary>
    public int TimeoutMs { get; init; } = 60_000;

    /// <summary>
    /// Whether the site's certificate goes unchecked.
    /// </summary>
    public bool SkipTlsVerification { get; init; }

    /// <summary>
    /// Whether a proxy of the pool is used.
    /// </summary>
    public ProxyUse Proxy { get; init; }

    /// <summary>
    /// Country the proxy should be in and whose timezone Chrome has, or <c>null</c> for any.
    /// </summary>
    public string? Country { get; init; }

    /// <summary>
    /// Languages the page is asked for, empty for the default of the settings.
    /// </summary>
    public IReadOnlyList<string> Languages { get; init; } = [];
}
