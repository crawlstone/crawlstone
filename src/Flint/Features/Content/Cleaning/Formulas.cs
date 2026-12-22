using AngleSharp.Dom;
using Flint.Features.Content.Dom;

namespace Flint.Features.Content.Cleaning;

// A formula reads as its TeX source when the page carries it
public sealed class Formulas(PageElements elements)
{
    private readonly Descendants _sources = Descendants.Of(elements.Where(IsSource));

    public string? TextOf(IElement element) =>
        TexOf(element) is { Length: > 0 } tex
            ? $"${tex}$"
            : null;

    private string? TexOf(IElement element) =>
        element.LocalName switch
        {
            "math" => _sources.FirstIn(element)?.TextContent.Trim(),

            "script" when element.GetAttribute("type")?.StartsWith("math/tex", StringComparison.Ordinal) is true =>
                element.TextContent.Trim(),

            _ => null
        };

    private static bool IsSource(IElement element) =>
        element.LocalName == "annotation" && element.GetAttribute("encoding") == "application/x-tex";
}
