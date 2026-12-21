using System.Text.Json.Serialization;

namespace Flint.Features.Fetching;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ScreenshotAction : PageAction
{
    public bool FullPage { get; init; }

    public int? Quality { get; init; }

    public Viewport? Viewport { get; init; }
}
