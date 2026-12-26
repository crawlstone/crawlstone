using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Options;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Fetch.Verdicts;
using Microsoft.Playwright;

namespace Crawlstone.Engine.Fetch.Visits;

// Leaves out what a page does without: media, ads and trackers, for its text also images and fonts
internal sealed class ResourceFilter(FetchNeeds needs, BrowserSettings settings)
{
    private readonly bool _blocksAds = settings.BlockAds && needs.BlockAds;

    // Letters of another width break a picture's lines elsewhere
    private readonly bool _blocksLooks =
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
            "media" => settings.BlockMedia,
            "image" or "font" => _blocksLooks || IsAd(request),

            // Whoever asks for the page of an ad service gets it, a frame of one in another page is an ad
            "document" => request.Frame.ParentFrame is not null && IsAd(request),
            _ => IsAd(request)
        };

    private bool IsAd(IRequest request) =>
        _blocksAds
        && Uri.TryCreate(request.Url, UriKind.Absolute, out var url)
        && AdHosts.Contains(url.IdnHost)
        && !(AdHosts.IsConsentService(url.IdnHost) && IsOnConsentPage(request));

    // Without the service there is nothing on it but a blur
    private static bool IsOnConsentPage(IRequest request) =>
        Uri.TryCreate(request.Frame.Page.MainFrame.Url, UriKind.Absolute, out var page)
        && ConsentAddress.IsMarked(page);

    private static bool IsPicture(PageAction action) => action is ScreenshotAction or PdfAction;
}
