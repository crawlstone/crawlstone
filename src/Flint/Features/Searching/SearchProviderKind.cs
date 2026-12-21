using System.Text.Json.Serialization;

namespace Flint.Features.Searching;

public enum SearchProviderKind
{
    [JsonStringEnumMemberName("searxng")]
    SearXng,
    Brave,
    Serper
}
