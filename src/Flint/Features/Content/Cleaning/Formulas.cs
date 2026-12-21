using AngleSharp.Dom;
using Flint.Features.Content.Dom;

namespace Flint.Features.Content.Cleaning;

// A formula reads as its TeX source when the page carries it
public static class Formulas
{
    public static void Replace(IElement body, CancellationToken cancellationToken)
    {
        foreach (var element in body.Elements(cancellationToken))
        {
            if (TexOf(element) is not { Length: > 0 } tex) continue;

            var text = element.Owner!.CreateTextNode($"${tex}$");
            element.Parent?.ReplaceChild(text, element);
        }
    }

    private static string? TexOf(IElement element) =>
        element.LocalName switch
        {
            "math" => element.QuerySelector("annotation[encoding='application/x-tex']")?.TextContent.Trim(),

            "script" when element.GetAttribute("type")?.StartsWith("math/tex", StringComparison.Ordinal) is true =>
                element.TextContent.Trim(),

            _ => null
        };
}
