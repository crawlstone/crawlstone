using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Fetching;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record TypeAction : PageAction
{
    public required string Text { get; init; }

    public string? Selector { get; init; }
}
