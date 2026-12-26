using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Searching;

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
    Serper
}
