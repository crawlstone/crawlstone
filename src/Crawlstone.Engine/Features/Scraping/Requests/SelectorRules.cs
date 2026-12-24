using Crawlstone.Engine.Features.Content.Cleaning;
using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Features.Scraping.Requests;

internal static class SelectorRules
{
    private const int MaxSelectors = 50;

    private const int MaxLength = 500;

    // Before the fetch: a selector the content reader refuses would cost the caller the page
    public static string? ProblemOf(IReadOnlyList<string> selectors)
    {
        if (selectors.Count > MaxSelectors) return $"There can be up to {MaxSelectors} selectors.";
        if (selectors.Any(selector => selector is null)) return "A selector can't be null.";

        return selectors
            .Select(ParseProblemOf)
            .FirstOrDefault(problem => problem is not null);
    }

    // The browser reads this one, which knows more selectors than Crawlstone
    public static string? ProblemOf(string? selector) =>
        selector is not null && (string.IsNullOrWhiteSpace(selector) || selector.Length > MaxLength)
            ? $"The selector must have between 1 and {MaxLength} characters."
            : null;

    private static string? ParseProblemOf(string selector)
    {
        try
        {
            SelectorParser.Parse(selector);
            return null;
        }
        catch (CrawlstoneException refused)
        {
            return refused.Error.Message;
        }
    }
}
