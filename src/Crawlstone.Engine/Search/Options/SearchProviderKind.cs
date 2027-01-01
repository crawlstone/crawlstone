using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Search.Options;

/// <summary>
/// A search service.
/// </summary>
public enum SearchProviderKind
{
    /// <summary>
    /// A SearXNG instance.
    /// </summary>
    [JsonStringEnumMemberName("searxng")]
    SearXng,
    /// <summary>
    /// The hosted search API of Brave.
    /// </summary>
    Brave,
    /// <summary>
    /// The hosted search API of Serper.
    /// </summary>
    Serper,
    /// <summary>
    /// The hosted search API of Litescrape.
    /// </summary>
    Litescrape
}
