using Microsoft.Playwright;

namespace Crawlstone.Engine.Features.Fetching.Browsing;

/// <summary>Whether what is typed now goes to the site of the page, or into a frame of another one.</summary>
internal static class FrameFocus
{
    // Its root knows, also one that is closed to the page's scripts
    private const string IsFocused = "element => element.getRootNode().activeElement === element";

    // An `embed` has no such property
    private const string IsOpen = "element => (element.contentDocument ?? null) !== null";

    /// <summary>Follows the focus from the page down into each frame that has it.</summary>
    public static async Task<bool> IsAtHomeAsync(IPage page)
    {
        var site = new NamedSite(new Uri(page.Url));
        var frame = page.MainFrame;

        while (true)
        {
            var looked = await Task.WhenAll(frame.ChildFrames.Select(child => LookAsync(page, child)));
            var focused = Array.Find(looked, look => look.HasFocus);
            if (focused.Frame is not { } inner) return true;
            if (!focused.IsOpen && !await IsOfAsync(site, inner)) return false;

            frame = inner;
        }
    }

    private static async Task<(IFrame Frame, bool HasFocus, bool IsOpen)> LookAsync(IPage page, IFrame frame)
    {
        try
        {
            await using var element = await frame.FrameElementAsync();
            var hasFocus = await element.EvaluateAsync<bool>(IsFocused);

            return (frame, hasFocus, hasFocus && await element.EvaluateAsync<bool>(IsOpen));
        }
        catch (PlaywrightException) when (!page.IsClosed)
        {
            // The page has taken it away
            return (frame, HasFocus: false, IsOpen: false);
        }
    }

    // The frame can lie about its origin, and its address says nothing of a sandbox
    private static async Task<bool> IsOfAsync(NamedSite site, IFrame frame) =>
        site.Covers(frame.Url) && site.Covers(await frame.EvaluateAsync<string>("() => self.origin"));
}
