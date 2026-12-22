using System.Collections.Concurrent;
using Microsoft.Playwright;

namespace Flint.Features.Fetching.Browsing;

/// <summary>
/// Takes the frames of a page out of its layout while text is typed, but for those the focus is in: none of them can
/// take the focus then, whatever its scripts do. It works from outside, where the frame has no say.
/// </summary>
internal sealed class FrameScreen(IPage page)
{
    // Its root knows, also one that is closed to the page's scripts
    private const string IsFocused = "element => element.getRootNode().activeElement === element";

    private const string IsOpen = "element => element.contentDocument !== null";

    private const string Hide =
        """
        element => {
            const { style } = element;
            const before = [style.getPropertyValue('display'), style.getPropertyPriority('display')];
            style.setProperty('display', 'none', 'important');
            return before;
        }
        """;

    // Whether it has taken the focus meanwhile, which nothing typed has reached then
    private const string Show =
        """
        (element, before) => {
            const isFocused = element.getRootNode().activeElement === element;
            element.style.setProperty('display', before[0], before[1]);
            return isFocused;
        }
        """;

    private readonly ConcurrentBag<(IElementHandle Element, string[] Before)> _hidden = [];

    /// <summary>Hides the frames; false when the focus is in one of another site.</summary>
    public Task<bool> HideAsync() => FollowFocusAsync(hides: true);

    /// <summary>Whether what is typed now would stay on the site of the page.</summary>
    public Task<bool> IsClearAsync() => FollowFocusAsync(hides: false);

    /// <summary>Shows the frames again; true when one of them has taken the focus.</summary>
    public async Task<bool> ShowAsync()
    {
        var shown = _hidden.Select(frame => AskAsync(frame.Element, Show, frame.Before));
        var haveFocus = await Task.WhenAll(shown);

        return haveFocus.Contains(true);
    }

    // From the page down into each frame that has the focus
    private async Task<bool> FollowFocusAsync(bool hides)
    {
        var site = new NamedSite(new Uri(page.Url));
        var frame = page.MainFrame;

        while (true)
        {
            var looking = frame.ChildFrames.Select(child => LookAsync(child, hides));
            var looked = await Task.WhenAll(looking);
            var (inner, element) = Array.Find(looked, one => one.Element is not null);
            if (element is null) return true;
            if (!await IsOfAsync(site, inner, element)) return false;

            frame = inner;
        }
    }

    // With its element when it has the focus
    private async Task<(IFrame Frame, IElementHandle? Element)> LookAsync(IFrame frame, bool hides)
    {
        try
        {
            var element = await frame.FrameElementAsync();
            if (await element.EvaluateAsync<bool>(IsFocused)) return (frame, element);
            if (hides) _hidden.Add((element, await element.EvaluateAsync<string[]>(Hide)));
        }
        catch (PlaywrightException) when (!page.IsClosed)
        {
            // The page has taken it away
        }

        return (frame, null);
    }

    // The frame can lie about its origin, its address says nothing of a sandbox, and a page may look into its own
    private static async Task<bool> IsOfAsync(NamedSite site, IFrame frame, IElementHandle element)
    {
        if (await element.EvaluateAsync<bool>(IsOpen)) return true;

        return site.Covers(frame.Url) && site.Covers(await frame.EvaluateAsync<string>("() => self.origin"));
    }

    private async Task<bool> AskAsync(IElementHandle element, string script, object argument)
    {
        try
        {
            return await element.EvaluateAsync<bool>(script, argument);
        }
        catch (PlaywrightException) when (!page.IsClosed)
        {
            // The page has taken it away
            return false;
        }
    }
}
