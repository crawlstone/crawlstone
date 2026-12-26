using System.Text.RegularExpressions;

namespace Crawlstone.Tests.Conventions.Support;

// Reads Razor and HTML text: style and paint attributes in either quote, style elements, and what comments hide
public static partial class Markup
{
    // An attribute's value in double, single or no quotes
    private const string QuotedValue = """\s*=\s*(?:"(?<value>[^"]*)"|'(?<value>[^']*)'|(?<value>[^\s>"']+))""";

    // The same, or a Razor expression in double quotes that holds quotes of its own: style="@($"width: {w}%")"
    private const string ExpressionOrQuotedValue =
        """\s*=\s*(?:"(?<value>@\(.*?\))"|"(?<value>[^"]*)"|'(?<value>[^']*)'|(?<value>[^\s>"']+))""";

    // Every style attribute's value with its line; one built by an expression is read where it is literal
    public static IEnumerable<(int Line, string Value)> StyleAttributes(string markup) =>
        Attributes(StyleAttribute(), markup);

    // Every SVG paint attribute's value with its line, which takes none, currentColor or a class instead
    public static IEnumerable<(int Line, string Value)> PaintAttributes(string markup) =>
        Attributes(PaintAttribute(), markup);

    // Styles live in the component's .razor.css or the library's stylesheets, never in a style element
    public static IEnumerable<int> StyleElementLines(string markup)
    {
        var code = WithoutComments(markup);
        return StyleElement().Matches(code).Select(match => LineAt(code, match.Index));
    }

    // The lines of input and textarea elements that write value and listen to oninput, which loses typed letters
    public static IEnumerable<int> UnboundTypingLines(string markup)
    {
        var code = WithoutComments(markup);

        return TextElement()
            .Matches(code)
            .Where(match => ValueExpression().IsMatch(match.Value) && InputHandler().IsMatch(match.Value))
            .Select(match => LineAt(code, match.Index));
    }

    // A component's lines with all but its C# left empty, so line numbers stay; @code ends a component
    public static IReadOnlyList<string> InCodeBlocks(IReadOnlyList<string> lines)
    {
        var markup = lines.TakeWhile(line => !CodeStart().IsMatch(line)).Count();

        return [.. lines.Select((line, index) => index < markup ? "" : line)];
    }

    // Razor and HTML comments become blanks of the same length, so what they hide counts for nothing
    public static string WithoutComments(string markup) => Comment().Replace(markup, Blank);

    // Strings of markup become blanks too, in attribute values and in @code: a sample names a component, not shows it
    public static string WithoutStringsOfMarkup(string markup)
    {
        var page = AttributeOfMarkup().Replace(markup, Blank);
        if (CodeBlock().Match(page) is not { Success: true } code) return page;

        var csharp = StringOfMarkup().Replace(RawString().Replace(page[code.Index..], Blank), Blank);
        return page[..code.Index] + csharp;
    }

    private static IEnumerable<(int Line, string Value)> Attributes(Regex attribute, string markup)
    {
        var code = WithoutComments(markup);

        return attribute
            .Matches(code)
            .Select(match => (LineAt(code, match.Index), match.Groups["value"].Value));
    }

    private static string Blank(Match match) => Regex.Replace(match.Value, "[^\n]", " ");

    private static int LineAt(string code, int index) => code[..index].Count(character => character == '\n') + 1;

    [GeneratedRegex(@"@\*.*?\*@|<!--.*?-->", RegexOptions.Singleline)]
    private static partial Regex Comment();

    [GeneratedRegex(@"(?<![\w-])style" + ExpressionOrQuotedValue, RegexOptions.IgnoreCase)]
    private static partial Regex StyleAttribute();

    [GeneratedRegex(@"(?<![\w-])(fill|stroke|stop-color|flood-color|lighting-color|color)" + QuotedValue,
        RegexOptions.IgnoreCase)]
    private static partial Regex PaintAttribute();

    [GeneratedRegex(@"<style\b", RegexOptions.IgnoreCase)]
    private static partial Regex StyleElement();

    // A whole start tag: a quoted value may hold the > of a lambda or a generic
    [GeneratedRegex("""<(input|textarea)\b(?:"@\(.*?\)"|"[^"]*"|'[^']*'|[^>"'])*>""", RegexOptions.IgnoreCase)]
    private static partial Regex TextElement();

    [GeneratedRegex("""(?<![\w:-])value\s*=\s*["']?@""", RegexOptions.IgnoreCase)]
    private static partial Regex ValueExpression();

    [GeneratedRegex(@"(?<![\w:-])@oninput\s*=")]
    private static partial Regex InputHandler();

    [GeneratedRegex(@"^\s*@(code|functions)\b")]
    private static partial Regex CodeStart();

    [GeneratedRegex(@"@code\s*\{")]
    private static partial Regex CodeBlock();

    // An attribute value with a tag in it; one that starts with @ is a Razor expression, whose markup renders
    [GeneratedRegex(@"(?<==\s*)""(?!@)[^""\n]*<[A-Z][^""\n]*""")]
    private static partial Regex AttributeOfMarkup();

    [GeneratedRegex(@"\$*""{3,}[\s\S]*?""{3,}")]
    private static partial Regex RawString();

    // A regular or interpolated C# string with a tag in it
    [GeneratedRegex(@"\$?@?""(?:[^""\\\n]|\\.)*<[A-Z](?:[^""\\\n]|\\.)*""")]
    private static partial Regex StringOfMarkup();
}
