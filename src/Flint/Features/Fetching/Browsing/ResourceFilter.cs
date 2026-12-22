using Microsoft.Playwright;

namespace Flint.Features.Fetching.Browsing;

/// <summary>Leaves out what a page's text does without: media, fonts, ads and trackers.</summary>
internal sealed class ResourceFilter(FetchNeeds needs, BrowserSettings settings)
{
    private readonly bool _blocksAds = settings.BlockAds && needs.BlockAds;

    private readonly bool _blocksImages =
        settings.BlockMedia && needs.Screenshot is null && !needs.Actions.Any(IsPicture);

    public async Task AttachAsync(IBrowserContext context)
    {
        if (!_blocksAds && !settings.BlockMedia) return;

        await context.RouteAsync("**/*", DecideAsync);
    }

    private async Task DecideAsync(IRoute route)
    {
        try
        {
            if (IsLeftOut(route.Request))
                await route.AbortAsync(RequestAbortErrorCode.BlockedByClient);
            else
                await route.ContinueAsync();
        }
        catch (PlaywrightException)
        {
            // The page is gone, and the request with it
        }
    }

    private bool IsLeftOut(IRequest request) =>
        request.ResourceType switch
        {
            "media" or "font" => settings.BlockMedia,
            "image" => _blocksImages || IsAd(request),

            // Whoever asks for the page of an ad service gets it, a frame of one in another page is an ad
            "document" => request.Frame.ParentFrame is not null && IsAd(request),
            _ => IsAd(request)
        };

    private bool IsAd(IRequest request) =>
        _blocksAds
        && Uri.TryCreate(request.Url, UriKind.Absolute, out var url)
        && AdHosts.Contains(url.IdnHost);

    private static bool IsPicture(PageAction action) => action is ScreenshotAction or PdfAction;
}
