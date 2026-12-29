using AngleSharp.Dom;
using Crawlstone.Engine.Content.Dom;

namespace Crawlstone.Engine.Content.Cleanup;

/// <summary>
/// Gives lazy images their real source, removes tracking pixels and turns inline data into its alt text on request.
/// </summary>
public static class Images
{
    private static readonly string[] Placeholders =
        ["placeholder", "blank.", "spacer.", "1x1", "transparent.", "lazyload"];

    // The name of the file alone, since a real picture can be "logo-transparent.png"
    private static readonly string[] StandIns = ["spacer", "blank", "1x1", "transparent"];

    private static readonly string[] LazySources = ["data-src", "data-lazy-src", "data-original"];

    public static void Resolve(IElement body, bool removeBase64, CancellationToken cancellationToken)
    {
        var elements = body.Elements(cancellationToken);
        var sources = Descendants.Of(elements.Where(IsSource));
        var pictures = new HashSet<IElement>();

        foreach (var image in elements.Where(element => element.LocalName == "img"))
        {
            if (SourceOf(image) is { } source) image.SetAttribute("src", source);

            var shown = image.GetAttribute("src");

            if (IsPixel(image) || IsStandIn(image))
                image.Remove();
            else if (string.IsNullOrEmpty(shown) || (removeBase64 && IsData(shown)))
                ReplaceWithAlt(image);
        }

        string? SourceOf(IElement image) =>
            IsPlaceholder(image.GetAttribute("src"))
                ? OwnSourceOf(image) ?? PictureSourceOf(image)
                : null;

        // A picture shows one image, the others in it have no source from it
        string? PictureSourceOf(IElement image) =>
            image.Closest("picture") is { } picture && pictures.Add(picture)
                ? SetOf(sources.FirstIn(picture))
                : null;
    }

    public static void RemoveBase64(IElement body, CancellationToken cancellationToken)
    {
        var images = body
            .Elements(cancellationToken)
            .Where(element => element.LocalName == "img" && IsData(element.GetAttribute("src")));

        foreach (var image in images)
        {
            ReplaceWithAlt(image);
        }
    }

    private static bool IsSource(IElement element) => element.LocalName == "source" && SetOf(element) is not null;

    private static string? SetOf(IElement? source) =>
        LargestOf(source?.GetAttribute("data-srcset")) ?? LargestOf(source?.GetAttribute("srcset"));

    private static bool IsPlaceholder(string? source) =>
        string.IsNullOrEmpty(source)
        || IsData(source)
        || IsNamedPlaceholder(source);

    private static bool IsNamedPlaceholder(string? source) =>
        source is not null
        && Placeholders.Any(name => source.Contains(name, StringComparison.OrdinalIgnoreCase));

    private static bool IsData(string? source) =>
        source?.StartsWith("data:", StringComparison.OrdinalIgnoreCase) is true;

    private static string? OwnSourceOf(IElement image)
    {
        var lazy = LazySources
            .Select(image.GetAttribute)
            .FirstOrDefault(value => !string.IsNullOrEmpty(value) && !IsData(value));

        return lazy
            ?? LargestOf(image.GetAttribute("data-srcset"))
            ?? LargestOf(image.GetAttribute("srcset"));
    }

    private static string? LargestOf(string? set) =>
        set is not null && SourceSet.Largest(set) is { } largest && !IsData(largest)
            ? largest
            : null;

    // Some sites put the placeholder of an image beside it, as an element of its own
    private static bool IsStandIn(IElement image) =>
        string.IsNullOrWhiteSpace(image.GetAttribute("alt"))
        && IsNameOfStandIn(NameOf(image))
        && (IsPicture(image.NextElementSibling) || IsPicture(image.PreviousElementSibling));

    private static bool IsNameOfStandIn(string name) =>
        name.Contains("placeholder", StringComparison.OrdinalIgnoreCase)
        || name.Contains("lazyload", StringComparison.OrdinalIgnoreCase)
        || StandIns.Contains(name, StringComparer.OrdinalIgnoreCase);

    private static string NameOf(IElement image)
    {
        var path = (image.GetAttribute("src") ?? "").Split('?', '#')[0];
        return IsData(path) ? "" : path[(path.LastIndexOf('/') + 1)..].Split('.')[0];
    }

    private static bool IsPicture(IElement? element) =>
        element is { LocalName: "img" }
        && (!IsPlaceholder(element.GetAttribute("src")) || OwnSourceOf(element) is not null);

    private static bool IsPixel(IElement image) => IsTiny(image, "width") || IsTiny(image, "height");

    private static bool IsTiny(IElement image, string side) =>
        image.GetAttribute(side)?.Trim() is "0" or "1" or "2" or "1px" or "2px";

    private static void ReplaceWithAlt(IElement image)
    {
        var alt = image.Owner!.CreateTextNode(image.GetAttribute("alt") ?? "");
        image.Parent?.ReplaceChild(alt, image);
    }
}
