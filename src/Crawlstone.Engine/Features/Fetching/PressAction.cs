using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Fetching;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record PressAction : PageAction
{
    public required string Key { get; init; }
}
