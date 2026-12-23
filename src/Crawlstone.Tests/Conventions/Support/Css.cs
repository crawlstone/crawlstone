using System.Text.RegularExpressions;

namespace Crawlstone.Tests.Conventions.Support;

// Reads a stylesheet's text: the declarations of every block at any depth, and rules nested inside rules
public static partial class Css
{
    // Each declaration with its line; selectors and at-rule preludes such as (max-width: 768px) are no declarations
    public static IEnumerable<(int Line, string Value)> Declarations(string css)
    {
        var code = Code(css);

        foreach (var block in Blocks(code))
        {
            foreach (var (start, end) in block.OwnSegments)
            {
                foreach (Match declaration in Declaration().Matches(code[start..end]))
                {
                    yield return (LineAt(code, start + declaration.Index), declaration.Groups["value"].Value);
                }
            }
        }
    }

    // The line of every block opened inside a rule's block; only at-rules (@media, @keyframes) may hold blocks
    public static IEnumerable<int> NestedRuleLines(string css)
    {
        var code = Code(css);

        return Blocks(code)
            .Where(block => block.Parent is { } parent && !parent.Header.StartsWith('@'))
            .Select(block => LineAt(code, block.Open));
    }

    private static List<Block> Blocks(string code)
    {
        var blocks = new List<Block>();
        var open = new Stack<Block>();
        var statementStart = 0;

        for (var index = 0; index < code.Length; index++)
        {
            switch (code[index])
            {
                case '{':
                    var header = code[statementStart..index].Trim();
                    var block = new Block(header, statementStart, index, open.FirstOrDefault());
                    open.Push(block);
                    blocks.Add(block);
                    statementStart = index + 1;
                    break;

                case '}':
                    if (open.TryPop(out var closed)) closed.Close = index;
                    statementStart = index + 1;
                    break;

                case ';':
                    statementStart = index + 1;
                    break;
            }
        }

        return blocks;
    }

    // Comments, strings and url() contents become blanks of the same length, so braces in them count for nothing
    private static string Code(string css)
    {
        var code = Comment().Replace(css, Blank);
        code = Text().Replace(code, Blank);
        return Url().Replace(code, Blank);
    }

    private static string Blank(Match match) => Regex.Replace(match.Value, "[^\n]", " ");

    private static int LineAt(string code, int index) => code[..index].Count(character => character == '\n') + 1;

    [GeneratedRegex(@"/\*.*?\*/", RegexOptions.Singleline)]
    private static partial Regex Comment();

    [GeneratedRegex("\"[^\"\n]*\"|'[^'\n]*'")]
    private static partial Regex Text();

    [GeneratedRegex(@"url\([^)]*\)", RegexOptions.IgnoreCase)]
    private static partial Regex Url();

    [GeneratedRegex(@"(?<property>-*[a-zA-Z][\w-]*)\s*:\s*(?<value>[^;]+)")]
    private static partial Regex Declaration();

    private sealed class Block
    {
        private readonly List<Block> _children = [];

        public Block(string header, int headerStart, int open, Block? parent)
        {
            Header = header;
            HeaderStart = headerStart;
            Open = open;
            Parent = parent;
            parent?._children.Add(this);
        }

        public string Header { get; }

        public int HeaderStart { get; }

        public int Open { get; }

        public Block? Parent { get; }

        public int? Close { get; set; }

        // The block's text between its children, each child's selector or prelude included in the child
        public IEnumerable<(int Start, int End)> OwnSegments
        {
            get
            {
                if (Close is not { } close) yield break;

                var start = Open + 1;

                foreach (var child in _children)
                {
                    yield return (start, child.HeaderStart);
                    start = (child.Close ?? close) + 1;
                }

                yield return (start, close);
            }
        }
    }
}
