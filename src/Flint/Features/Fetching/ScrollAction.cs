using System.Text.Json.Serialization;

namespace Flint.Features.Fetching;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ScrollAction : PageAction
{
    public ScrollDirection Direction { get; init; } = ScrollDirection.Down;

    public ScrollAmount? Amount { get; init; }

    public string? Selector { get; init; }
}
