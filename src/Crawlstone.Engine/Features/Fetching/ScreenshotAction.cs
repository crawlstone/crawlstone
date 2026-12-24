using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Fetching;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ScreenshotAction : PageAction
{
    public bool FullPage { get; init; }

    public int? Quality { get; init; }

    public Viewport? Viewport { get; init; }
}
