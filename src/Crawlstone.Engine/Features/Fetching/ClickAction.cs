using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Fetching;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ClickAction : PageAction
{
    public required string Selector { get; init; }

    public bool All { get; init; }
}
