using System.Text;
using AngleSharp.Css.Dom;
using AngleSharp.Css.Parser;
using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Features.Content.Cleaning;

// Own steps, since AngleSharp's matching of combinators is exponential in the depth
/// <summary>
/// Splits a caller's selector into steps.
/// </summary>
public static class SelectorParser
{
    private const int MaxLength = 500;

    private const int MaxSteps = 16;

    private static readonly CssSelectorParser Compounds = new();

    private static readonly string[] TakesSelectors = [":not(", ":is(", ":where(", ":matches("];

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
        if (compound.Contains(":has", StringComparison.OrdinalIgnoreCase) || HasNestedCombinator(compound))
            throw Refused(selector);

        return Compounds.ParseSelector(compound) ?? throw Refused(selector);
    }

    private static bool HasNestedCombinator(string compound) =>
        TakesSelectors.Any(function => ArgumentsOf(compound, function).Any(IsCombined));

    private static IEnumerable<string> ArgumentsOf(string compound, string function)
    {
        var start = compound.IndexOf(function, StringComparison.OrdinalIgnoreCase);
        if (start < 0) return [];

        var open = start + function.Length;
        var close = compound.LastIndexOf(')');

        return close < open
            ? []
            : compound[open..close].Split(',');
    }

    private static bool IsCombined(string argument) =>
        argument.Trim().Any(character => char.IsWhiteSpace(character) || character is '>' or '~' or '+');

    private static CrawlstoneException Refused(string selector)
    {
        var message = $"'{selector}' is not a CSS selector Crawlstone supports.";

        return new CrawlstoneException(new CrawlstoneError(ErrorCode.InvalidRequest, message));
    }
}
