using System.Globalization;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Wordprocessing;

namespace Crawlstone.Engine.Features.Content.Documents.Word;

/// <summary>
/// What a style of a Word document says, itself or through the style it is based on.
/// A style is told by its name, since its id is written in the language of Word.
/// </summary>
public sealed class WordStyles(Styles? styles)
{
    // Styles may be based on each other in a circle
    private const int MaxDepth = 32;

    // The outline level of text that is no heading
    private const int BodyText = 9;

    private readonly Dictionary<string, Style> _styles = (styles?.Elements<Style>() ?? [])
        .Where(style => style.StyleId?.Value is not null)
        .DistinctBy(style => style.StyleId!.Value!)
        .ToDictionary(style => style.StyleId!.Value!);

    private readonly string? _default = styles
        ?.Elements<Style>()
        .FirstOrDefault(style => style.Type?.Value == StyleValues.Paragraph && style.Default?.Value == true)
        ?.StyleId?.Value;

    /// <summary>
    /// The level of a heading from 1 to 6, or null for text.
    /// </summary>
    public int? HeadingLevelOf(Paragraph paragraph)
    {
        var properties = paragraph.ParagraphProperties;
        var styles = Of(properties?.ParagraphStyleId?.Val?.Value ?? _default);
        var outline = properties?.OutlineLevel?.Val?.Value
            ?? styles
                .Select(style => style.StyleParagraphProperties?.OutlineLevel?.Val?.Value ?? LevelOfName(style))
                .FirstOrDefault(level => level is not null);

        return outline is >= 0 and < BodyText
            ? Math.Min(outline.Value + 1, 6)
            : null;
    }

    /// <summary>
    /// The list a paragraph is an item of, by itself or by its style.
    /// </summary>
    public NumberingProperties? NumberingOf(Paragraph paragraph)
    {
        var properties = paragraph.ParagraphProperties;

        return properties?.NumberingProperties
            ?? Of(properties?.ParagraphStyleId?.Val?.Value ?? _default)
                .Select(style => style.StyleParagraphProperties?.NumberingProperties)
                .FirstOrDefault(numbering => numbering is not null);
    }

    public bool IsBold(Run run) => Is<Bold>(run);

    public bool IsItalic(Run run) => Is<Italic>(run);

    public bool IsStruck(Run run) => Is<Strike>(run) || Is<DoubleStrike>(run);

    public bool IsHidden(Run run) => Is<Vanish>(run);

    // By itself or by the style of its characters; what the style of its paragraph says is no emphasis
    private bool Is<T>(Run run) where T : OnOffType
    {
        var properties = run.RunProperties;
        var toggle = properties?.GetFirstChild<T>()
            ?? Of(properties?.RunStyle?.Val?.Value)
                .Select(style => style.StyleRunProperties?.GetFirstChild<T>())
                .FirstOrDefault(found => found is not null);

        return toggle is not null && toggle.Val?.Value != false;
    }

    private IEnumerable<Style> Of(string? id)
    {
        for (var depth = 0; depth < MaxDepth && id is not null && _styles.TryGetValue(id, out var style); depth++)
        {
            yield return style;
            id = style.BasedOn?.Val?.Value;
        }
    }

    // Not every program writes the outline levels of the styles Word brings along
    private static int? LevelOfName(Style style)
    {
        var name = style.StyleName?.Val?.Value?.ToLowerInvariant();
        if (name == "title") return 0;
        if (name?.StartsWith("heading ", StringComparison.Ordinal) != true) return null;

        return int.TryParse(name["heading ".Length..], CultureInfo.InvariantCulture, out var level)
            ? level - 1
            : null;
    }
}
