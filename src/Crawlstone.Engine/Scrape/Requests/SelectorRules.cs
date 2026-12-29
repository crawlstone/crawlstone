using Crawlstone.Engine.Content.Cleanup;
using Crawlstone.Engine.Content.Options;
using Crawlstone.Engine.Infrastructure.Errors;
using FluentValidation;

namespace Crawlstone.Engine.Scrape.Requests;

internal static class SelectorRules
{
    private const int MaxSelectors = 50;

    private const int MaxLength = 2_048;

    private const int MaxAttributeLength = 200;

    // Before the fetch: a selector the content reader refuses would cost the caller the page
    public static IRuleBuilderOptionsConditions<T, IReadOnlyList<string>> Selectors<T>(
        this IRuleBuilder<T, IReadOnlyList<string>> rule) =>
        rule
            .Must(selectors => selectors.Count <= MaxSelectors)
            .WithMessage($"There can be up to {MaxSelectors} selectors.")
            .Must(selectors => selectors.All(selector => selector is not null))
            .WithMessage("A selector can't be null.")
            .HasNoProblem(FirstProblemOf);

    // The browser reads this one, which knows more selectors than Crawlstone
    public static string? ProblemOf(string? selector) =>
        selector is not null && (string.IsNullOrWhiteSpace(selector) || selector.Length > MaxLength)
            ? $"The selector must have between 1 and {MaxLength} characters."
            : null;

    public static string? ProblemOf(IReadOnlyList<AttributeSelector> selectors)
    {
        if (selectors.Count is 0 or > MaxSelectors)
            return $"`attributes` needs between 1 and {MaxSelectors} selectors.";

        return selectors
            .Select(ProblemOf)
            .FirstOrDefault(problem => problem is not null);
    }

    private static string? ProblemOf(AttributeSelector asked)
    {
        if (asked?.Selector is null || string.IsNullOrWhiteSpace(asked.Attribute))
            return "Each selector of `attributes` needs a `selector` and an `attribute`.";
        if (asked.Attribute.Length > MaxAttributeLength)
            return $"The name of an attribute can have up to {MaxAttributeLength} characters.";

        return ParseProblemOf(asked.Selector);
    }

    private static string? FirstProblemOf(IReadOnlyList<string> selectors) =>
        selectors
            .Select(ParseProblemOf)
            .FirstOrDefault(problem => problem is not null);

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
