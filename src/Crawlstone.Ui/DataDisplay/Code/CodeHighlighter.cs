using System.Text.RegularExpressions;

namespace Crawlstone.Ui.DataDisplay.Code;

/// <summary>
/// Cuts code into the pieces that are colored. The code may be anybody's page, so no pattern backtracks and what it
/// yields is text, never markup.
/// </summary>
public static class CodeHighlighter
{
    /// <summary>
    /// How much of a code is colored; the rest follows as one plain piece, since each piece is an element.
    /// </summary>
    public const int MaxColored = 50_000;

    // A name of a group is the kind of its piece, and the color in CodeText.razor.css
    private static readonly Dictionary<CodeSyntax, Regex> Patterns = new()
    {
        [CodeSyntax.Shell] = Pattern(
            """
            (?<text>"(?:[^"\\\n]|\\.)*"?|'[^']*'?)
            | \\.
            | (?<name>\$\w+)
            | (?:^|\s)(?<number>--?[A-Za-z][\w-]*)
            | ^(?<keyword>curl|export|docker|dotnet|npx?)\b
            """),

        [CodeSyntax.CSharp] = Pattern(
            """
            (?<comment>//.*)
            | (?<text>\$?@?"(?:[^"\\\n]|\\.)*"?)
            | \b(?<keyword>using|var|new|await|async|return|public|class|record|static|void|string|int|bool
                |true|false|null|if|else|foreach|in)\b
            | \b(?<number>\d[\d_.]*)\b
            | \b(?<name>[A-Z]\w*)\b
            """),

        [CodeSyntax.Json] = Pattern(
            """
            (?<name>"(?:[^"\\\n]|\\.)*")\s*:
            | (?<text>"(?:[^"\\\n]|\\.)*"?)
            | \b(?<keyword>true|false|null)\b
            | (?<number>-?\b\d[\d.eE+-]*)
            """),

        [CodeSyntax.Html] = Pattern(
            """
            (?<comment><!--(?:[\s\S]*?-->|[\s\S]*))
            | (?<tag></?[A-Za-z!][\w:-]*|/?>)
            | \b(?<name>[A-Za-z][\w:-]*)=(?<text>"[^"]*"?|'[^']*'?)
            """),

        [CodeSyntax.Markdown] = Pattern(
            """
            ^(?<tag>[#]{1,6}\ .*)
            | ^(?<comment>```.*|>.*)
            | ^\s*(?<keyword>[-*+]|\d+\.)\s
            | (?<number>`[^`\n]+`)
            | \[(?<text>[^\]\[\n]*)\]\((?<name>[^)(\s]*)\)
            | (?<keyword>\*\*[^*\n]+\*\*)
            """)
    };

    /// <summary>
    /// The pieces of a code, which put together are the code again.
    /// </summary>
    public static IReadOnlyList<CodeToken> TokensOf(string code, CodeSyntax syntax)
    {
        if (!Patterns.TryGetValue(syntax, out var pattern)) return [new CodeToken(null, code)];

        var tokens = new List<CodeToken>();
        var end = 0;
        foreach (var piece in PiecesOf(code[..Math.Min(code.Length, MaxColored)], pattern))
        {
            if (piece.Index > end) tokens.Add(new CodeToken(null, code[end..piece.Index]));

            tokens.AddRange(PartsOf(new CodeToken(piece.Name, piece.Value), syntax));
            end = piece.Index + piece.Length;
        }

        if (end < code.Length) tokens.Add(new CodeToken(null, code[end..]));

        return tokens;
    }

    /// <summary>
    /// The pieces of each line; a piece over several lines is cut at their ends.
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<CodeToken>> LinesOf(string code, CodeSyntax syntax)
    {
        var whole = string.Join('\n', TextLines.Of(code));
        if (whole.Length == 0) return [.. TextLines.Of(code).Select(_ => Array.Empty<CodeToken>())];

        List<List<CodeToken>> lines = [[]];
        foreach (var token in TokensOf(whole, syntax))
        {
            var parts = token.Text.Split('\n');
            AddTo(lines[^1], token.Kind, parts[0]);
            foreach (var part in parts[1..])
            {
                lines.Add([]);
                AddTo(lines[^1], token.Kind, part);
            }
        }

        return lines;
    }

    // The body of a call is JSON in quotes of the shell
    private static IReadOnlyList<CodeToken> PartsOf(CodeToken piece, CodeSyntax syntax) =>
        syntax is CodeSyntax.Shell && piece.Text.StartsWith("'{", StringComparison.Ordinal)
            ? TokensOf(piece.Text, CodeSyntax.Json)
            : [piece];

    private static void AddTo(List<CodeToken> line, string? kind, string text)
    {
        if (text.Length > 0) line.Add(new CodeToken(kind, text));
    }

    private static IEnumerable<Group> PiecesOf(string code, Regex pattern) =>
        pattern
            .Matches(code)
            .SelectMany(match => match.Groups.Values.Skip(1))
            .Where(group => group is { Success: true, Length: > 0 })
            .OrderBy(group => group.Index);

    private static Regex Pattern(string pattern) =>
        new(pattern, RegexOptions.NonBacktracking | RegexOptions.IgnorePatternWhitespace | RegexOptions.Multiline);
}
