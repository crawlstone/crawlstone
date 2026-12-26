namespace Crawlstone.Engine.Features.Fetching.Browsing;

// What scrolls on a page, which is a box in it for many apps, and scripts that move it
internal static class PageScroller
{
    // Finds what scrolls up and down: the page or, if that stands still, the big box in its middle
    public const string Find =
        """
        () => {
          const page = document.scrollingElement ?? document.documentElement;
          if (page.scrollHeight > innerHeight + 1) return page;
          const isScroller = box => !box.closest('textarea, dialog, [role=dialog]')
            && box.scrollHeight > box.clientHeight + 1
            && box.clientWidth >= innerWidth / 2 && box.clientHeight >= innerHeight / 2
            && /auto|scroll|overlay/.test(getComputedStyle(box).overflowY);
          return document.elementsFromPoint(innerWidth / 2, innerHeight / 2).find(isScroller) ?? page;
        }
        """;

    // How much of a box that scrolls in place of the page is out of sight
    public const string HiddenHeight =
        $$"""
        () => {
          const box = ({{Find}})();
          const page = document.scrollingElement ?? document.documentElement;
          return box === page ? 0 : box.scrollHeight - box.clientHeight;
        }
        """;

    // Shows every part once so what loads on sight does; takes the height to stop at and the pause per step in ms
    public const string ScrollThrough =
        $$"""
        async (highest, pause) => {
          const page = ({{Find}})();
          for (let top = 0; top < Math.min(page.scrollHeight, highest); top += page.clientHeight || innerHeight) {
            page.scrollTo({ top, behavior: 'instant' });
            await new Promise(resolve => setTimeout(resolve, pause));
          }
          page.scrollTo({ top: 0, behavior: 'instant' });
        }
        """;
}
