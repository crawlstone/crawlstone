using System.Text.Json;
using AngleSharp.Dom;
using Flint.Features.Content.Dom;

namespace Flint.Features.Content.Cleaning;

// A formula reads as its TeX source when the page carries it, else as TeX written from its MathML
public sealed class Formulas(PageElements elements)
{
    public const string ClassName = "math";

    private const int LongestSource = 20_000;

    private readonly Descendants _sources = Descendants.Of(elements.Where(IsSource));

    public string? TextOf(IElement element) =>
        TexOf(element) is { Length: > 0 } tex
            ? $"${SpacedText.Of(tex)}$"
            : null;

    private string? TexOf(IElement element) =>
        element.LocalName switch
        {
            "math" => (SourceOf(element) ?? MathTex.Of(element)).Trim(),

            "script" when element.GetAttribute("type")?.StartsWith("math/tex", StringComparison.Ordinal) is true =>
                element.TextContent.Trim(),

            _ => null
        };

    private string? SourceOf(IElement math) =>
        _sources.FirstIn(math)?.TextContent
        ?? WikiSourceOf(math.GetAttribute("data-mw"))
        ?? math.GetAttribute("alttext");

    // Wikipedia keeps what its authors wrote beside the formula: `{"body":{"extsrc":"f(x)"}}`
    private static string? WikiSourceOf(string? json)
    {
        if (json is null or { Length: > LongestSource }) return null;

        try
        {
            using var data = JsonDocument.Parse(json);

            return data.RootElement.ValueKind == JsonValueKind.Object
                && data.RootElement.TryGetProperty("body", out var body)
                && body.ValueKind == JsonValueKind.Object
                && body.TryGetProperty("extsrc", out var source)
                && source.ValueKind == JsonValueKind.String
                    ? source.GetString()
                    : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static bool IsSource(IElement element) =>
        element.LocalName == "annotation" && element.GetAttribute("encoding") == "application/x-tex";
}
