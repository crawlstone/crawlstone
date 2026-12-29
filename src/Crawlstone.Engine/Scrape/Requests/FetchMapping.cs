using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Scrape.Formats;

namespace Crawlstone.Engine.Scrape.Requests;

// A scrape request as the fetching sees it
internal static class FetchMapping
{
    extension(ScrapeRequest request)
    {
        public ScreenshotSpec? ScreenshotSpec =>
            request.Formats
                .OfType<ScreenshotFormat>()
                .Select(format => new ScreenshotSpec(format.FullPage, format.Quality, format.Format, format.Viewport))
                .FirstOrDefault();

        public FetchRequest FetchWithin(TimeSpan timeout) =>
            new(
                Url: request.Url,
                Needs: request.FetchNeeds,
                Headers: request.Request.Headers,
                SkipTls: request.Request.SkipTlsVerification,
                Proxy: request.Request.Proxy,
                Country: request.Request.Country,
                Languages: request.Request.Languages,
                Timeout: timeout,
                Purpose: FetchPurpose.Page
            );

        private FetchNeeds FetchNeeds =>
            new(
                Mode: request.Browser.Mode,
                Wait: TimeSpan.FromMilliseconds(request.Browser.WaitForMs),
                WaitSelector: request.Browser.WaitForSelector,
                Mobile: request.Browser.Mobile,
                BlockAds: request.Browser.BlockAds,
                Actions: request.Browser.Actions,
                Screenshot: request.ScreenshotSpec,
                HostDelay: null
            )
            {
                Viewport = request.Browser.Viewport,
                ColorScheme = request.Browser.ColorScheme,
                IncludeFrames = request.Browser.IncludeFrames
            };
    }
}
