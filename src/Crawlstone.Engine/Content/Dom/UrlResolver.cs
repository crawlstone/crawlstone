using AngleSharp.Dom;
using Crawlstone.Engine.Content.Pipeline;

namespace Crawlstone.Engine.Content.Dom;

/// <summary>
/// Makes every address of a page absolute and removes those that run a script.
/// </summary>
public static class UrlResolver
{
    private static readonly string[] Attributes =
        ["href", "src", "poster", "data-src", "data-lazy-src", "data-original"];

    private static readonly string[] SetAttributes = ["srcset", "data-srcset"];

    public static Uri BaseOf(IDocument document, Uri finalUrl)
    {
        var href = document.QuerySelector("base[href]")?.GetAttribute("href");

        // A base past the limit would take every address of the page with it
        return Resolve(finalUrl, href) is { Scheme: "http" or "https" } resolved
            && resolved.AbsoluteUri.Length <= PageBudget.MaxAddress
                ? resolved
                : finalUrl;
    }

    public static void Absolutize(IDocument document, Uri baseUrl, PageBudget budget)
    {
        foreach (var element in document.Elements(budget.Token))
        {
            foreach (var name in Attributes)
            {
                AbsolutizeAttribute(element, name, baseUrl, budget);
            }

            foreach (var name in SetAttributes)
            {
                AbsolutizeSet(element, name, baseUrl, budget);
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

    private static void AbsolutizeAttribute(IElement element, string name, Uri baseUrl, PageBudget budget)
    {
        var value = element.GetAttribute(name);
        if (value is null || value.StartsWith("data:", StringComparison.OrdinalIgnoreCase)) return;

        // An empty link is the page itself, an empty image is none
        var isNone = name != "href" && string.IsNullOrWhiteSpace(value);

        if (!isNone && AddressOf(value, baseUrl, budget) is { } address)
            element.SetAttribute(name, address);
        else
            element.RemoveAttribute(name);
    }

    private static void AbsolutizeSet(IElement element, string name, Uri baseUrl, PageBudget budget)
    {
        if (element.GetAttribute(name) is not { } value) return;

        var candidates = SourceSet
            .Parse(value)
            .Select(candidate => (Url: AddressOf(candidate.Url, baseUrl, budget) ?? "", candidate.Descriptor))
            .Where(candidate => candidate.Url.Length > 0)
            .Select(candidate => $"{candidate.Url} {candidate.Descriptor}".TrimEnd());
        element.SetAttribute(name, string.Join(", ", candidates));
    }

    private static string? AddressOf(string reference, Uri baseUrl, PageBudget budget) =>
        baseUrl.IsFile && IsRelativeToFile(reference, baseUrl)
            ? reference
            : budget.Address(reference, url => Resolve(baseUrl, url));

    // A file a caller sent has no address, so what is relative in it stays as it was written
    private static bool IsRelativeToFile(string reference, Uri baseUrl) =>
        reference.Length <= PageBudget.MaxAddress
        && Resolve(baseUrl, reference) is { IsFile: true }
        && !reference.TrimStart().StartsWith("file:", StringComparison.OrdinalIgnoreCase);
}
