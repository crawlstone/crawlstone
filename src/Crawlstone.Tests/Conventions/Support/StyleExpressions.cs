using System.Text.RegularExpressions;

namespace Crawlstone.Tests.Conventions.Support;

// Styles a component builds in code: a Razor expression in a style attribute, or a C# string holding a declaration
public static partial class StyleExpressions
{
    // The value with every expression standing for a number, so "width: @(size)px" reads "width: 1px"
    public static string Filled(string value) =>
        value.StartsWith("@(", StringComparison.Ordinal)
            ? string.Join(' ', LiteralsIn(value))
            : RazorExpression().Replace(value, "1");

    // Every C# string that starts like a declaration ("width: ", "--x: "), each hole in it standing for a number
    public static IEnumerable<(int Line, string Value)> DeclarationsIn(string code) =>
        StringLiteral()
            .Matches(code)
            .Select(match => (Line: LineAt(code, match.Index), Value: FilledText(match)))
            .Where(literal => Declaration().IsMatch(literal.Value));

    private static IEnumerable<string> LiteralsIn(string code) =>
        StringLiteral()
            .Matches(code)
            .Select(FilledText);

    private static string FilledText(Match literal) => Hole().Replace(literal.Groups["text"].Value, "1");

    private static int LineAt(string code, int index) => code[..index].Count(character => character == '\n') + 1;

    [GeneratedRegex(@"@\([^()]*\)|@[A-Za-z_][\w.]*")]
    private static partial Regex RazorExpression();

    [GeneratedRegex(@"\$?@?""(?<text>(?:[^""\\\n]|\\.)*)""")]
    private static partial Regex StringLiteral();

    [GeneratedRegex(@"\{[^{}]*\}")]
    private static partial Regex Hole();

    [GeneratedRegex(@"^\s*-{0,2}[a-z][a-z-]*\s*:\s+\S")]
    private static partial Regex Declaration();
}
