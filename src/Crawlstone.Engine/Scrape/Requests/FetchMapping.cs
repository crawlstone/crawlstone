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
                .Select(format => new ScreenshotSpec(format.FullPage, format.Quality, format.Format, format.Viewport)
                {
                    Selector = format.Selector,
                    Clip = format.Clip
                })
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
            )
            {
                TakesFiles = request.TakesFiles
            };

        public bool TakesFiles => request.Formats.OfType<RawBase64Format>().Any();

        // Bytes alone are to be the site's own, and a browser has only what it made of them
        public BrowserMode FetchMode =>
            request.Formats is [RawBase64Format] && !request.AskedNeeds.RequiresBrowser
                ? BrowserMode.Never
                : request.Browser.Mode;

        private FetchNeeds FetchNeeds =>
            request.AskedNeeds with
            {
                Mode = request.FetchMode
            };

        private FetchNeeds AskedNeeds =>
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
