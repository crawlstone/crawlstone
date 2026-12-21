using AngleSharp.Dom;
using Flint.Features.Content.Dom;

namespace Flint.Features.Content.Reading;

// The links and images of a DOM whose addresses are absolute
public static class LinkReader
{
    public const int MaxLinks = 100_000;

    // Zero-width and direction marks belong to the text, never to a link's label
    private static readonly char[] Marks =
        ['\u200B', '\u200C', '\u200D', '\u200E', '\u200F', '\u202A', '\u202B', '\u202C', '\u202D', '\u202E', '\uFEFF'];

    public static IReadOnlyList<PageLink> Links(INode root, CancellationToken cancellationToken) =>
    [
        .. root
            .Elements(cancellationToken)
            .Where(element => element.LocalName is "a" or "area" && element.HasAttribute("href"))
            .DistinctBy(element => element.GetAttribute("href"), StringComparer.Ordinal)
            .Take(MaxLinks)
            .Select(element => new PageLink(element.GetAttribute("href")!, LabelOf(element)))
    ];

    public static IReadOnlyList<PageImage> Images(INode root, CancellationToken cancellationToken) =>
    [
        .. root
            .Elements(cancellationToken)
            .Where(element => element.LocalName == "img" && IsAddress(element.GetAttribute("src")))
            .DistinctBy(element => element.GetAttribute("src"), StringComparer.Ordinal)
            .Take(MaxLinks)
            .Select(ImageOf)
    ];

    /// <summary>Where a crawl can go from here: web pages only, each once, without fragments.</summary>
    public static IReadOnlyList<Uri> Discovered(INode root, CancellationToken cancellationToken) =>
    [
        .. root
            .Elements(cancellationToken)
            .Select(TargetOf)
            .Select(target => Uri.TryCreate(target, UriKind.Absolute, out var url) ? url : null)
            .Where(url => url is { Scheme: "http" or "https" })
            .Select(url => new Uri(url!.GetLeftPart(UriPartial.Query)))
            .DistinctBy(url => url.AbsoluteUri, StringComparer.Ordinal)
            .Take(MaxLinks)
    ];

    private static PageImage ImageOf(IElement image) =>
        new(image.GetAttribute("src")!, MetadataText.Clean(image.GetAttribute("alt")));

    private static string? TargetOf(IElement element) =>
        element.LocalName switch
        {
            "a" or "area" => element.GetAttribute("href"),
            "frame" => element.GetAttribute("src"),
            _ => null
        };

    private static bool IsAddress(string? source) =>
        !string.IsNullOrEmpty(source) && !source.StartsWith("data:", StringComparison.OrdinalIgnoreCase);

    private static string? LabelOf(IElement link)
    {
        var text = string.Concat(link.TextContent.Where(character => !Marks.Contains(character)));
        var spaced = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

        return MetadataText.Clean(spaced)
            ?? MetadataText.Clean(link.QuerySelector("img[alt]")?.GetAttribute("alt"))
            ?? MetadataText.Clean(link.GetAttribute("aria-label"));
    }
}
