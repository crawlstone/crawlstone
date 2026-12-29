using System.Text;
using System.Text.RegularExpressions;
using AngleSharp.Css.Dom;
using AngleSharp.Css.Parser;
using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Content.Cleanup;

// Own steps, since AngleSharp's matching of combinators is exponential in the depth
/// <summary>
/// Splits a caller's selector into steps.
/// </summary>
public static partial class SelectorParser
{
    private const int MaxLength = 500;

    private const int MaxSteps = 16;

    private static readonly CssSelectorParser Compounds = new();

    public static IReadOnlyList<IReadOnlyList<SelectorStep>> Parse(string selector)
    {
        if (selector.Length > MaxLength) throw Refused(selector[..50] + "…");

        return
        [
            .. SplitList(selector).Select(chain => ParseChain(chain, selector))
        ];
    }

    // Commas inside brackets, parentheses and quotes separate nothing
    private static IEnumerable<string> SplitList(string selector)
    {
        var start = 0;

        foreach (var position in TopLevel(selector).Where(position => selector[position] == ','))
        {
            yield return selector[start..position];
            start = position + 1;
        }

        yield return selector[start..];
    }

    private static IReadOnlyList<SelectorStep> ParseChain(string chain, string selector)
    {
        var steps = new List<SelectorStep>();
        var compound = new StringBuilder();
        var combinator = ' ';
        var top = TopLevel(chain).ToHashSet();

        for (var position = 0; position <= chain.Length; position++)
        {
            var character = position < chain.Length ? chain[position] : ' ';
            var separates = position == chain.Length
                || (top.Contains(position) && (char.IsWhiteSpace(character) || character is '>' or '+' or '~'));

            if (!separates)
            {
                compound.Append(character);
                continue;
            }

            if (compound.Length > 0)
            {
                steps.Add(new SelectorStep(combinator, Compile(compound.ToString(), selector)));
                compound.Clear();
                combinator = ' ';
            }

            if (character is '>' or '+' or '~') combinator = character;
        }

        if (steps.Count is 0 or > MaxSteps || combinator != ' ') throw Refused(selector);

        return steps;
    }

    // The positions outside every bracket, parenthesis and quote
    private static IEnumerable<int> TopLevel(string selector)
    {
        var depth = 0;
        var quote = '\0';

        for (var position = 0; position < selector.Length; position++)
        {
            var character = selector[position];

            if (character == '\\')
                position++;
            else if (quote != '\0')
                quote = character == quote ? '\0' : quote;
            else if (character is '"' or '\'')
                quote = character;
            else if (character is '(' or '[')
                depth++;
            else if (character is ')' or ']')
                depth--;
            else if (depth == 0)
                yield return position;
        }
    }

    // `:has()` and a combinator inside `:not()` would bring the exponential matching back
    private static ISelector Compile(string compound, string selector)
    {
        // Read back, a comma that belongs to a name looks like that of a list
        var checkable = Compounds.ParseSelector(EscapedComma().Replace(compound, "_"));
        if (checkable is null || !SelectorBounds.Holds(checkable)) throw Refused(selector);

        return Compounds.ParseSelector(compound) ?? throw Refused(selector);
    }

    [GeneratedRegex(@"\\(,|0{0,4}2c)", RegexOptions.IgnoreCase)]
    private static partial Regex EscapedComma();

    private static CrawlstoneException Refused(string selector)
    {
        var message = $"'{selector}' is not a CSS selector Crawlstone supports.";

        return new CrawlstoneException(new CrawlstoneError(ErrorCode.InvalidRequest, message));
    }
}
