using System.Text.Json.Serialization;
using Flint.Features.Fetching;

namespace Flint.Features.Scraping;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ScreenshotFormat : FormatRequest
{
    public bool FullPage { get; init; }

    public int? Quality { get; init; }

    public ImageFormat Format { get; init; }

    public Viewport? Viewport { get; init; }
}
