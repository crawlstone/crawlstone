using AngleSharp.Dom;
using Crawlstone.Engine.Content.Cleanup;
using Crawlstone.Engine.Content.Options;
using Crawlstone.Engine.Content.Pipeline;
using Crawlstone.Engine.Content.Results;

namespace Crawlstone.Engine.Content.Metadata;

/// <summary>
/// Reads the attributes a caller asks for, as the page has them.
/// </summary>
public static class AttributeReader
{
    /// <summary>
    /// Most values of all selectors together.
    /// </summary>
    public const int MaxValues = 100_000;

    private const string Part = "rest of the attributes";

    public static IReadOnlyList<PageAttribute> Read(
        IDocument document, IReadOnlyList<AttributeSelector> selectors, PageBudget budget)
    {
        var (count, length) = (0, 0L);
        var tally = new SelectorTally();

        return [.. selectors.Select(Read)];

        PageAttribute Read(AttributeSelector asked)
        {
            var values = SelectorMatcher
                .Select(document.DocumentElement, [asked.Selector], tally, budget.Token)
                .Select(element => element.GetAttribute(asked.Attribute))
                .OfType<string>()
                .TakeWhile(IsWithin)
                .ToList();

            return new PageAttribute(asked.Selector, asked.Attribute, values);
        }

        bool IsWithin(string value)
        {
            length += value.Length;
            if (++count <= MaxValues) return budget.Fits(Part, length);

            budget.Warn($"Only the first {MaxValues} attributes are listed.");
            return false;
        }
    }
}
