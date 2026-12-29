using System.Text.Json;
using AngleSharp.Dom;
using Crawlstone.Engine.Content.Dom;
using Crawlstone.Engine.Content.Metadata;

namespace Crawlstone.Engine.Content.Cleanup;

/// <summary>
/// Writes a formula as its TeX source when the page carries it, else as TeX made from its MathML.
/// </summary>
public sealed class Formulas(PageElements elements)
{
    public const string ClassName = "crawlstone-formula";

    private const string Display = @"{\displaystyle";

    private const int LongestSource = 20_000;

    private readonly Descendants _sources = Descendants.Of(elements.Where(IsSource));

    /// <summary>
    /// Whether the cleaning made this element of a formula.
    /// </summary>
    public static bool IsFormula(IElement element) => element.GetAttribute("class") == ClassName;

    public string? TextOf(IElement element) =>
        TexOf(element) is { Length: > 0 } tex
            ? $"${SpacedText.Of(Bare(tex))}$"
            : null;

    private string? TexOf(IElement element) =>
        element.LocalName switch
        {
            "math" => (SourceOf(element) ?? MathTex.Of(element)).Trim(),

            "script" when element.GetAttribute("type")?.StartsWith("math/tex", StringComparison.Ordinal) is true =>
                element.TextContent.Trim(),

            _ => null
        };

    // Wikipedia wraps each formula in the size it shows it in
    private static string Bare(string tex) =>
        tex.StartsWith(Display, StringComparison.Ordinal) && ClosesAtItsEnd(tex)
            ? tex[Display.Length..^1]
            : tex;

    private static bool ClosesAtItsEnd(string tex)
    {
        var level = 0;

        for (var index = 0; index < tex.Length; index++)
        {
            if (tex[index] == '\\')
                index++;
            else if (tex[index] == '{')
                level++;
            else if (tex[index] == '}' && --level == 0)
                return index == tex.Length - 1;
        }

        return false;
    }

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
            using var data = JsonDocument.Parse(JsonEscapes.WithoutUnstorable(json));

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
