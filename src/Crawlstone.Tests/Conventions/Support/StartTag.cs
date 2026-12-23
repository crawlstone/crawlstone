using System.Text.RegularExpressions;

namespace Crawlstone.Tests.Conventions.Support;

// A start tag of Razor markup, an element's or a component's, with its attributes as they are written
public sealed partial record StartTag(int Line, string Name, IReadOnlyList<(string Name, string Value)> Attributes)
{
    private const string Expression = "@";

    // Comments hide what they hold; a < in C# starts a tag here too, which has no attribute a rule asks for
    public static IEnumerable<StartTag> In(string markup)
    {
        var text = Markup.WithoutComments(markup);

        return Opening()
            .Matches(text)
            .Select(match => Read(text, match));
    }

    public string? ValueOf(string attribute) =>
        Attributes
            .Where(entry => entry.Name == attribute)
            .Select(entry => entry.Value)
            .FirstOrDefault();

    // What handles the event in .NET: @onclick="Open", or onclick="@Open", which Razor takes as well
    public string? HandlerOf(string browserEvent)
    {
        if (ValueOf(Expression + browserEvent) is { } handler) return handler;

        return ValueOf(browserEvent) is { } value && value.StartsWith(Expression)
            ? value
            : null;
    }

    private static StartTag Read(string text, Match opening)
    {
        var attributes = new List<(string Name, string Value)>();
        var at = opening.Index + opening.Length;

        while (Attribute().Match(text, at) is { Success: true } attribute)
        {
            var start = attribute.Index + attribute.Length;
            var end = attribute.Groups["equals"].Success
                ? EndOfValue(text, start)
                : start;

            attributes.Add((attribute.Groups["name"].Value, text[start..end].Trim('"', '\'')));
            at = end;
        }

        var line = text[..opening.Index].Count(character => character == '\n') + 1;
        return new StartTag(line, opening.Groups["name"].Value, attributes);
    }

    private static int EndOfValue(string text, int start)
    {
        if (start < text.Length && text[start] is '"' or '\'') return EndOfQuoted(text, start);

        return start + Unquoted().Match(text, start).Length;
    }

    // An expression may hold the quote that ends the value, inside its parentheses: class="@Css("a > b")"
    private static int EndOfQuoted(string text, int start)
    {
        var quote = text[start];
        var isExpression = false;
        var depth = 0;

        for (var at = start + 1; at < text.Length; at++)
        {
            var character = text[at];
            if (depth == 0 && character == quote) return at + 1;

            if (character == '@') isExpression = true;
            else if (isExpression && character == '(') depth++;
            else if (depth > 0 && character == ')') depth--;
            else if (depth > 0 && character == '"') at += CSharpString().Match(text, at).Length - 1;
        }

        // Parentheses that never close are text, as in title="a@b (c"
        var next = text.IndexOf(quote, start + 1);
        return next < 0
            ? text.Length
            : next + 1;
    }

    [GeneratedRegex(@"<(?<name>[A-Za-z][\w.-]*)")]
    private static partial Regex Opening();

    [GeneratedRegex(@"\G(?:\s|/(?!>))*(?<name>[^\s=>/""']+)(?<equals>\s*=\s*)?")]
    private static partial Regex Attribute();

    [GeneratedRegex(@"\G[^\s>]*")]
    private static partial Regex Unquoted();

    // At least its quote, so that one without an end moves on as well
    [GeneratedRegex(@"\G""(?:(?:[^""\\\n]|\\.)*"")?")]
    private static partial Regex CSharpString();
}
