using Flint.Infrastructure.Errors;

namespace Flint.Features.Scraping;

/// <summary>What a browser leaves beside the page. Nothing turns it into files yet, so it is refused.</summary>
internal static class BrowserOutputs
{
    public static void EnsureNone(ScrapeRequest request)
    {
        if (request.Formats.OfType<ScreenshotFormat>().Any()) throw Unsupported("Screenshots");
        if (request.Browser.Actions.Count > 0) throw Unsupported("Actions");
    }

    private static FlintException Unsupported(string what) =>
        new(new FlintError(ErrorCode.Unprocessable, $"{what} are not available yet."));
}
