using System.Text.Json.Serialization;

namespace Crawlstone.Features.Searching;

public enum SearchProviderKind
{
    [JsonStringEnumMemberName("searxng")]
    SearXng,
    Brave,
    Serper
}
