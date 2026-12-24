using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Fetching;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record WaitAction : PageAction
{
    public int? Milliseconds { get; init; }

    public string? Selector { get; init; }
}
