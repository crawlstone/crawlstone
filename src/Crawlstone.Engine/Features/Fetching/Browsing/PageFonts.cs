using Microsoft.Playwright;

namespace Crawlstone.Engine.Features.Fetching.Browsing;

/// <summary>Waits for a page's letters before it is shown, but not for a font that a site holds back.</summary>
internal static class PageFonts
{
    // Longer than the 3 s in which Chrome shows nothing in place of a font
    private const int LongestMs = 4_000;

    // What didn't come once is not waited for again on that page
    private const string Loaded =
        """
        async longest => {
          if (globalThis.isWithoutFonts) return;
          const late = new Promise(resolve => setTimeout(() => resolve(true), longest));
          globalThis.isWithoutFonts = await Promise.race([document.fonts.ready.then(() => false), late]);
        }
        """;

    public static async Task WaitAsync(PageScripts scripts)
    {
        try
        {
            await scripts.RunAsync<object>(Loaded, LongestMs);
        }
        catch (PlaywrightException)
        {
            // The page left meanwhile, and what it became can be shown too
        }
    }
}
