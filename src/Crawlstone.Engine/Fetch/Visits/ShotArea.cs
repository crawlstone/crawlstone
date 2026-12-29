using Crawlstone.Engine.Fetch.Requests;

namespace Crawlstone.Engine.Fetch.Visits;

// Which part of a page a picture can show
internal static class ShotArea
{
    // Chrome paints no higher picture reliably
    private const int LongestSide = 16_384;

    // The file format can't count further
    private const int LongestSideOfWebp = 16_383;

    // A picture takes four times that in memory, 250 MB
    private const int MostPixels = 3_840 * LongestSide;

    // The first visible element as [x, y, width, height] on the page; what loads on sight is shown it beforehand
    public const string Element =
        """
        (selector, brings) => {
          let found = [];
          try { found = [...document.querySelectorAll(selector)]; } catch { }
          const sizeOf = element => element.getBoundingClientRect();
          const isShown = element => sizeOf(element).width >= 1 && sizeOf(element).height >= 1
            && element.checkVisibility({ opacityProperty: true, visibilityProperty: true });
          const element = found.find(isShown);
          if (!element) return null;
          element.scrollIntoView({ block: 'center', inline: 'nearest', behavior: 'instant' });
          if (brings) return [];
          scrollTo({ left: 0, top: 0, behavior: 'instant' });
          const box = sizeOf(element);
          return [box.x + scrollX, box.y + scrollY, box.width, box.height];
        }
        """;

    public const string PageSize =
        """
        () => {
          const page = document.scrollingElement ?? document.documentElement;
          return [0, 0, page.scrollWidth, page.scrollHeight];
        }
        """;

    public static int HighestOf(ImageFormat format, double width)
    {
        var longest = LongestOf(format);

        return (int)Math.Min(longest, MostPixels / Math.Max(1, width));
    }

    // What of the part lies on the page, or null
    public static ImageClip? Within(ImageClip part, double[] page)
    {
        var (left, top) = (Math.Max(0, part.X), Math.Max(0, part.Y));
        var width = Math.Min(part.X + part.Width, page[2]) - left;
        var height = Math.Min(part.Y + part.Height, page[3]) - top;

        return width >= 1 && height >= 1
            ? new ImageClip(left, top, width, height)
            : null;
    }

    // As much of the part from its top left corner as a picture can hold
    public static ImageClip Fitting(ImageClip part, ImageFormat format)
    {
        var width = Math.Min(part.Width, LongestOf(format));

        return part with
        {
            Width = width,
            Height = Math.Min(part.Height, HighestOf(format, width))
        };
    }

    private static int LongestOf(ImageFormat format) =>
        format is ImageFormat.Webp
            ? LongestSideOfWebp
            : LongestSide;
}
