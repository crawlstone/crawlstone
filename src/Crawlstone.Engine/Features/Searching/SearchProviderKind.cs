using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Searching;

public enum SearchProviderKind
{
    [JsonStringEnumMemberName("searxng")]
    SearXng,
    Brave,
    Serper
}
