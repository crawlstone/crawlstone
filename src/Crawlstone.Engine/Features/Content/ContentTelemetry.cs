using System.Diagnostics;

namespace Crawlstone.Engine.Features.Content;

internal static class ContentTelemetry
{
    private static readonly ActivitySource Source = new("Crawlstone.Content");

    // Covers the wait for a place too
    public static System.Diagnostics.Activity? Start(bool isDocument)
    {
        var span = Source.StartActivity("extract.content");
        span?.SetTag("crawlstone.kind", isDocument ? "document" : "page");

        return span;
    }
}
