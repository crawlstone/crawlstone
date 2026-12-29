using System.Buffers;
using System.Text;
using AngleSharp.Dom;
using Crawlstone.Engine.Content.Cleanup;
using Crawlstone.Engine.Content.Dom;

namespace Crawlstone.Engine.Content.Markdown;

/// <summary>
/// Hides signs that need no escape from the converter, which would escape each, until <see cref="Restore"/>.
/// </summary>
public static class LiteralText
{
    private const string Signs = "<>_*[]\\&";

    // Noncharacters of Unicode, one for each of the signs
    private const string Marks = "\uFDD0\uFDD1\uFDD2\uFDD3\uFDD4\uFDD5\uFDD6\uFDD7";

    private const char LessMark = '\uFDD0';

    private const char GreaterMark = '\uFDD1';

    private const char ClosingMark = '\uFDD5';

    private const char BackslashMark = '\uFDD6';

    private static readonly string[] Spoken = ["alt", "title"];

    private static readonly SearchValues<char> AnySign = SearchValues.Create(Signs + Marks);

    private static readonly SearchValues<char> AnyMark = SearchValues.Create(Marks);

    private static readonly SearchValues<char> AnyUnwritable = SearchValues.Create(Marks + "\r\n");

    public static void Prepare(IElement body, CancellationToken cancellationToken)
    {
        var elements = body.Elements(cancellationToken);
        var inCode = elements.Within("code", "pre");
        var inLinks = elements.Within("a");
        ClearAttributes(elements);

        foreach (var text in body.Nodes(cancellationToken).OfType<IText>().ToList())
        {
            if (text.Data.AsSpan().IndexOfAny(AnySign) < 0 || text.ParentElement is not { } parent) continue;

            var isCode = parent.LocalName is "code" or "pre" || inCode.Contains(parent);
            text.Data = isCode
                ? WithoutMarks(text.Data)
                : Marked(text.Data, Formulas.IsFormula(parent), IsMath(parent), IsInLink(parent));
        }

        bool IsInLink(IElement element) => element.LocalName == "a" || inLinks.Contains(element);
    }

    /// <summary>
    /// The Markdown with its signs, escaped where they would make a tag, a quote or a link.
    /// </summary>
    public static string Restore(string markdown)
    {
        if (markdown.AsSpan().IndexOfAny(AnyMark) < 0) return markdown;

        var restored = new StringBuilder(markdown.Length);
        var isStart = true;
        var isLabel = false;

        for (var index = 0; index < markdown.Length; index++)
        {
            var character = markdown[index];
            var sign = Marks.IndexOf(character);
            var next = index + 1 < markdown.Length ? markdown[index + 1] : ' ';
            var isRead = (character == LessMark && BeginsTag(next))
                || (character == GreaterMark && isStart)
                || (character == ClosingMark && (next == '(' || (next == ':' && isLabel)));
            if (isRead) restored.Append('\\');

            restored.Append(sign < 0 ? character : Signs[sign]);
            // `[1]: a` at the start of a line would name an address and show nothing
            isLabel = character != '\n' && (isLabel || (isStart && character == '['));
            isStart = character == '\n' || (isStart && IsListMark(character));
        }

        return restored.ToString();
    }

    // TeX for a script of the page, `<span class="math">\(x_1\)</span>`; its brackets may still be a link's
    private static bool IsMath(IElement element) => element.WrapperClasses.Contains("math");

    private static bool BeginsTag(char next) => char.IsAsciiLetter(next) || next is '/' or '!' or '?';

    // These reach the Markdown past the texts, and a blank line in one would end the link
    private static void ClearAttributes(PageElements elements)
    {
        foreach (var element in elements)
        {
            foreach (var name in Spoken)
            {
                if (element.GetAttribute(name) is { } value && value.AsSpan().IndexOfAny(AnyUnwritable) >= 0)
                    element.SetAttribute(name, SpacedText.Of(WithoutMarks(value)));
            }
        }
    }

    private static bool IsListMark(char character) =>
        char.IsAsciiDigit(character) || " \t>-*+.)".Contains(character);

    private static string WithoutMarks(string text) =>
        string.Concat(text.Where(character => !Marks.Contains(character)));

    private static string Marked(string text, bool isFormula, bool isMath, bool isInLink)
    {
        var marked = new StringBuilder(text.Length);
        var isAddress = false;

        for (var index = 0; index < text.Length; index++)
        {
            var character = text[index];
            if (Marks.Contains(character)) continue;

            if (char.IsWhiteSpace(character)) isAddress = false;
            if (character == ':' && text.AsSpan(index).StartsWith("://")) isAddress = true;

            // Bare, it would begin a tag, and TeX knows no escape for it
            var next = index + 1 < text.Length ? text[index + 1] : ' ';

            if (isFormula && character == '<' && BeginsTag(next))
            {
                marked.Append(BackslashMark).Append("lt ");
                continue;
            }

            // A link to Markdown, and TeX reads the escaped bracket as the end of the formula
            if (isFormula && character == ']' && next == '(')
            {
                marked.Append("] ");
                continue;
            }

            var sign = Signs.IndexOf(character);
            var isLiteral = isFormula
                || character is '<' or '>'
                || (character == ']' && !isInLink)
                || (isMath && character is ('_' or '*' or '\\'))
                || (character is '_' or '*' && isAddress)
                || IsInWord(text, index);
            marked.Append(sign >= 0 && isLiteral ? Marks[sign] : character);
        }

        return marked.ToString();
    }

    // `snake_case` is no emphasis
    private static bool IsInWord(string text, int index) =>
        text[index] == '_'
        && index > 0
        && index + 1 < text.Length
        && char.IsLetterOrDigit(text[index - 1])
        && char.IsLetterOrDigit(text[index + 1]);
}
