using AngleSharp.Dom;
using Crawlstone.Engine.Content.Dom;
using Crawlstone.Engine.Content.Pipeline;
using Crawlstone.Engine.Content.Results;

namespace Crawlstone.Engine.Content.Metadata;

/// <summary>
/// Reads the links and images of a DOM whose addresses are absolute.
/// </summary>
public static class LinkReader
{
    public const int MaxLinks = 100_000;

    public static IReadOnlyList<PageLink> Links(INode root, PageBudget budget)
    {
        var cancellationToken = budget.Token;
        var elements = root.Elements(cancellationToken);
        var described = elements.Where(element => element.LocalName == "img" && element.HasAttribute("alt"));
        var images = Descendants.Of(described);

        var links = elements
            .Where(element => element.LocalName is "a" or "area" && element.HasAttribute("href"))
            .DistinctBy(element => element.GetAttribute("href"), StringComparer.Ordinal);

        return
        [
            .. Limited(links, "links", budget)
                .Select(element => new PageLink(element.GetAttribute("href")!, LabelOf(element)))
        ];

        // A link's text may be the page's, and each link around it would read it whole
        string? LabelOf(IElement link) =>
            MetadataText.Clean(TextMarks.Without(SpacedText.StartOf(link, MetadataText.MaxLength, cancellationToken)))
            ?? MetadataText.Clean(images.FirstIn(link)?.GetAttribute("alt"))
            ?? MetadataText.Clean(link.GetAttribute("aria-label"));
    }

    public static IReadOnlyList<PageImage> Images(INode root, PageBudget budget)
    {
        var images = root
            .Elements(budget.Token)
            .Where(element => element.LocalName == "img" && IsAddress(element.GetAttribute("src")))
            .DistinctBy(element => element.GetAttribute("src"), StringComparer.Ordinal);

        return
        [
            .. Limited(images, "images", budget)
                .Select(ImageOf)
        ];
    }

    /// <summary>
    /// Where a crawl can go from here: web pages only, each once, without fragments.
    /// </summary>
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

    private static IEnumerable<IElement> Limited(IEnumerable<IElement> elements, string name, PageBudget budget)
    {
        var limited = elements
            .Take(MaxLinks + 1)
            .ToList();
        if (limited.Count > MaxLinks) budget.Warn($"Only the first {MaxLinks} {name} are listed.");

        return limited.Take(MaxLinks);
    }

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
}
