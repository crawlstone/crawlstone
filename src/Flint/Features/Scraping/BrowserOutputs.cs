using Flint.Infrastructure.Errors;

namespace Flint.Features.Scraping;

/// <summary>Crawls and batches still refuse screenshots and actions, since their results give no full links.</summary>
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
