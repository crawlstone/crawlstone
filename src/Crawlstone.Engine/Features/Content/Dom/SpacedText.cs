using System.Text;
using AngleSharp.Dom;

namespace Crawlstone.Engine.Features.Content.Dom;

// Text on one line, every run of whitespace one space
public static class SpacedText
{
    public static string Of(string? text) =>
        string.Join(' ', (text ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    /// <summary>The same with a space at an end where the text has some, since other text stands beside it.</summary>
    public static string WithEdges(string text)
    {
        var spaced = Of(text);
        if (spaced.Length == 0) return text.Length == 0 ? "" : " ";

        var start = char.IsWhiteSpace(text[0]) ? " " : "";
        var end = char.IsWhiteSpace(text[^1]) ? " " : "";
        return start + spaced + end;
    }

    /// <summary>The first text of the element, so elements around the same text cost little.</summary>
    public static string StartOf(IElement element, int length, CancellationToken cancellationToken)
    {
        var start = new StringBuilder();
        var isApart = false;

        foreach (var text in element.Nodes(cancellationToken).OfType<IText>())
        {
            foreach (var character in text.Data)
            {
                if (start.Length >= length) return start.ToString();

                if (char.IsWhiteSpace(character))
                {
                    isApart = start.Length > 0;
                    continue;
                }

                if (isApart) start.Append(' ');
                start.Append(character);
                isApart = false;
            }
        }

        return start.ToString();
    }
}
