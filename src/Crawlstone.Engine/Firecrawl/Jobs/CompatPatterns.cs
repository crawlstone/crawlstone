using System.Text.RegularExpressions;
using Crawlstone.Engine.Firecrawl.Requests;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Jobs.Crawls;

namespace Crawlstone.Engine.Firecrawl.Jobs;

// From Rust's syntax to .NET's, which reads `[[:alpha:]]` as something else without a word
internal static partial class CompatPatterns
{
    private static readonly Dictionary<string, string> Classes =
        new(StringComparer.Ordinal)
        {
            ["alnum"] = "0-9A-Za-z",
            ["alpha"] = "A-Za-z",
            ["ascii"] = @"\x00-\x7F",
            ["blank"] = @"\t ",
            ["cntrl"] = @"\x00-\x1F\x7F",
            ["digit"] = "0-9",
            ["graph"] = "!-~",
            ["lower"] = "a-z",
            ["print"] = " -~",
            ["punct"] = @"!-/:-@\[-`{-~",
            ["space"] = @"\t\n\v\f\r ",
            ["upper"] = "A-Z",
            ["word"] = "0-9A-Za-z_",
            ["xdigit"] = "0-9A-Fa-f"
        };

    public static IReadOnlyList<string> Of(string field, IReadOnlyList<string> sent) =>
        [.. sent.Select((pattern, index) => Of($"{field}[{index}]", pattern))];

    // What is wrong with the pattern, or null
    public static string? ProblemOf(string pattern)
    {
        try
        {
            return PathPatterns.ProblemOf(Of(path: "", pattern));
        }
        catch (CrawlstoneException refusal)
        {
            return refusal.Error.Message;
        }
    }

    // An empty one is refused with the job's other rules
    private static string Of(string path, string? pattern)
    {
        var isInSet = false;

        return Parts().Replace(pattern ?? "", part =>
        {
            var name = part.Groups["name"];

            switch (part.Value)
            {
                case "(?P<" when !isInSet:
                    return "(?<";
                case "]":
                    isInSet = false;
                    return part.Value;
                case ['[', ..] when isInSet:
                    return name.Success ? ClassOf(path, name.Value) : throw NestedSet(path);
                case "&&" or "--" or "~~" when isInSet:
                    throw NestedSet(path);
                case ['[', ..]:
                    // `[:a:]` alone is a whole set of its characters
                    isInSet = !name.Success;
                    return part.Value;
                default:
                    return part.Value;
            }
        });
    }

    private static string ClassOf(string path, string name) =>
        Classes.TryGetValue(name, out var characters)
            ? characters
            : throw CompatRefusals.Of(path, "This expression has a named class Crawlstone doesn't know.");

    // .NET takes each character of it for itself, and would match other pages without a word
    private static CrawlstoneException NestedSet(string path) =>
        CompatRefusals.Of(
            path,
            "This expression combines sets, as `[a-z&&[^x]]` does, which Crawlstone doesn't support. Write it as one "
            + @"set, and `\[` for the character.");

    // Escapes, starts of named groups, named classes, what combines sets, and a set's ends, whose first `]` is a character
    [GeneratedRegex(
        @"\\.|\(\?P<|\[:(?<name>\^?[a-z]+):\]|&&|--|~~|\[\^?\]?|\]",
        RegexOptions.Singleline | RegexOptions.ExplicitCapture | RegexOptions.CultureInvariant)]
    private static partial Regex Parts();
}
