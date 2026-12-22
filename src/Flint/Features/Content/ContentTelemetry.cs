using System.Diagnostics;

namespace Flint.Features.Content;

internal static class ContentTelemetry
{
    private static readonly ActivitySource Source = new("Flint.Content");

    /// <summary>The reading of a page, from its bytes to its formats, the wait for a place included.</summary>
    public static System.Diagnostics.Activity? Start(bool isDocument)
    {
        var span = Source.StartActivity("extract.content");
        span?.SetTag("flint.kind", isDocument ? "document" : "page");

        return span;
    }
}
