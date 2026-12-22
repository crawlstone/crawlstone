using System.Buffers;
using System.Text;
using AngleSharp.Dom;
using Flint.Features.Content.Cleaning;
using Flint.Features.Content.Dom;

namespace Flint.Features.Content.Markdown;

// Signs that mean nothing where they stand go past the converter, which would escape each, as characters no text holds
public static class LiteralText
{
    private const string Signs = "<>_*[]";

    // Noncharacters of Unicode, one for each of the signs
    private const string Marks = "\uFDD0\uFDD1\uFDD2\uFDD3\uFDD4\uFDD5";

    private const char LessMark = '\uFDD0';

    private const char GreaterMark = '\uFDD1';

    private static readonly SearchValues<char> AnySign = SearchValues.Create(Signs + Marks);

    private static readonly SearchValues<char> AnyMark = SearchValues.Create(Marks);

    public static void Prepare(IElement body, CancellationToken cancellationToken)
    {
        var elements = body.Elements(cancellationToken);
        var inCode = elements.Within("code", "pre");

        foreach (var text in body.Nodes(cancellationToken).OfType<IText>().ToList())
        {
            if (text.Data.AsSpan().IndexOfAny(AnySign) < 0 || text.ParentElement is not { } parent) continue;

            var isCode = parent.LocalName is "code" or "pre" || inCode.Contains(parent);
            text.Data = isCode ? WithoutMarks(text.Data) : Marked(text.Data, parent.HasClass(Formulas.ClassName));
        }
    }

    /// <summary>The Markdown with its signs, escaped where they would begin a tag or a quote.</summary>
    public static string Restore(string markdown)
    {
        if (markdown.AsSpan().IndexOfAny(AnyMark) < 0) return markdown;

        var restored = new StringBuilder(markdown.Length);
        var isStart = true;

        for (var index = 0; index < markdown.Length; index++)
        {
            var character = markdown[index];
            var sign = Marks.IndexOf(character);
            var next = index + 1 < markdown.Length ? markdown[index + 1] : ' ';
            var isRead = (character == LessMark && (char.IsAsciiLetter(next) || next is '/' or '!' or '?'))
                || (character == GreaterMark && isStart);
            if (isRead) restored.Append('\\');

            restored.Append(sign < 0 ? character : Signs[sign]);
            isStart = character == '\n' || (isStart && IsListMark(character));
        }

        return restored.ToString();
    }

    private static bool IsListMark(char character) =>
        char.IsAsciiDigit(character) || " \t>-*+.)".Contains(character);

    private static string WithoutMarks(string text) =>
        string.Concat(text.Where(character => !Marks.Contains(character)));

    private static string Marked(string text, bool isFormula)
    {
        var marked = new StringBuilder(text.Length);
        var isAddress = false;

        for (var index = 0; index < text.Length; index++)
        {
            var character = text[index];
            if (Marks.Contains(character)) continue;

            if (char.IsWhiteSpace(character)) isAddress = false;
            if (character == ':' && text.AsSpan(index).StartsWith("://")) isAddress = true;

            var sign = Signs.IndexOf(character);
            var isLiteral = isFormula
                || character is '<' or '>'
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
