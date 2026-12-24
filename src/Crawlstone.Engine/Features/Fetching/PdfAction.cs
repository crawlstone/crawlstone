using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Fetching;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record PdfAction : PageAction
{
    public string? Format { get; init; }

    public bool Landscape { get; init; }

    public double Scale { get; init; } = 1;
}
