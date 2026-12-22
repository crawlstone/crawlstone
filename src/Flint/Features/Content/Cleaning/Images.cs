using AngleSharp.Dom;
using Flint.Features.Content.Dom;

namespace Flint.Features.Content.Cleaning;

// Lazy images get their real source, tracking pixels go, inline data becomes its alt text on request
public static class Images
{
    private static readonly string[] Placeholders =
        ["placeholder", "blank.", "spacer.", "1x1", "transparent.", "lazyload"];

    private static readonly string[] LazySources = ["data-src", "data-lazy-src", "data-original"];

    public static void Resolve(IElement body, bool removeBase64, CancellationToken cancellationToken)
    {
        var elements = body.Elements(cancellationToken);
        var sources = Descendants.Of(elements.Where(IsSource));
        var pictures = new HashSet<IElement>();

        foreach (var image in elements.Where(element => element.LocalName == "img"))
        {
            if (SourceOf(image) is { } source) image.SetAttribute("src", source);

            if (IsPixel(image))
                image.Remove();
            else if (removeBase64 && IsData(image.GetAttribute("src")))
                ReplaceWithAlt(image);
        }

        string? SourceOf(IElement image) =>
            IsPlaceholder(image.GetAttribute("src"))
                ? OwnSourceOf(image) ?? PictureSourceOf(image)
                : null;

        // A picture shows one image, the others in it have no source from it
        string? PictureSourceOf(IElement image) =>
            image.Closest("picture") is { } picture && pictures.Add(picture)
                ? LargestOf(sources.FirstIn(picture)?.GetAttribute("srcset"))
                : null;
    }

    private static bool IsSource(IElement element) => element.LocalName == "source" && element.HasAttribute("srcset");

    private static bool IsPlaceholder(string? source) =>
        string.IsNullOrEmpty(source)
        || IsData(source)
        || Placeholders.Any(name => source.Contains(name, StringComparison.OrdinalIgnoreCase));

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

    private static bool IsPixel(IElement image) => IsTiny(image, "width") || IsTiny(image, "height");

    private static bool IsTiny(IElement image, string side) =>
        image.GetAttribute(side)?.Trim() is "0" or "1" or "2" or "1px" or "2px";

    private static void ReplaceWithAlt(IElement image)
    {
        var alt = image.Owner!.CreateTextNode(image.GetAttribute("alt") ?? "");
        image.Parent?.ReplaceChild(alt, image);
    }
}
