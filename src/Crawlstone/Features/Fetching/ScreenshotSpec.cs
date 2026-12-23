namespace Crawlstone.Features.Fetching;

public sealed record ScreenshotSpec(
    bool FullPage,
    int? Quality,
    ImageFormat Format,
    Viewport? Viewport);
