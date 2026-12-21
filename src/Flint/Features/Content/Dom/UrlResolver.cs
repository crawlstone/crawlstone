using AngleSharp.Dom;

namespace Flint.Features.Content.Dom;

// Every address becomes absolute once, here; a script's target is removed
public static class UrlResolver
{
    private static readonly string[] Attributes =
        ["href", "src", "poster", "data-src", "data-lazy-src", "data-original"];

    private static readonly string[] SetAttributes = ["srcset", "data-srcset"];

    public static Uri BaseOf(IDocument document, Uri finalUrl)
    {
        var href = document.QuerySelector("base[href]")?.GetAttribute("href");

        return Resolve(finalUrl, href) is { Scheme: "http" or "https" } resolved
            ? resolved
            : finalUrl;
    }

    public static void Absolutize(IDocument document, Uri baseUrl, CancellationToken cancellationToken)
    {
        foreach (var element in document.Elements(cancellationToken))
        {
            foreach (var name in Attributes)
            {
                AbsolutizeAttribute(element, name, baseUrl);
            }

            foreach (var name in SetAttributes)
            {
                AbsolutizeSet(element, name, baseUrl);
            }
        }
    }

    public static Uri? Resolve(Uri baseUrl, string? reference)
    {
        if (reference is null) return null;

        // Browsers drop tabs and line breaks inside an address, which would otherwise hide `javascript:`
        var cleaned = string
            .Concat(reference.Where(character => character is not ('\t' or '\r' or '\n')))
            .Trim();

        return Uri.TryCreate(baseUrl, cleaned, out var resolved) && !IsScript(resolved)
            ? resolved
            : null;
    }

    private static bool IsScript(Uri url) => url.Scheme is "javascript" or "vbscript";

    private static void AbsolutizeAttribute(IElement element, string name, Uri baseUrl)
    {
        var value = element.GetAttribute(name);
        if (value is null || value.StartsWith("data:", StringComparison.OrdinalIgnoreCase)) return;

        if (Resolve(baseUrl, value) is { } resolved)
            element.SetAttribute(name, resolved.AbsoluteUri);
        else
            element.RemoveAttribute(name);
    }

    private static void AbsolutizeSet(IElement element, string name, Uri baseUrl)
    {
        if (element.GetAttribute(name) is not { } value) return;

        var candidates = SourceSet
            .Parse(value)
            .Select(candidate => (Url: Resolve(baseUrl, candidate.Url), candidate.Descriptor))
            .Where(candidate => candidate.Url is not null)
            .Select(candidate => $"{candidate.Url!.AbsoluteUri} {candidate.Descriptor}".TrimEnd());
        element.SetAttribute(name, string.Join(", ", candidates));
    }
}
