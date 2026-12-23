using System.Text.Json.Serialization;

namespace Crawlstone.Features.Fetching;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record WaitAction : PageAction
{
    public int? Milliseconds { get; init; }

    public string? Selector { get; init; }
}
