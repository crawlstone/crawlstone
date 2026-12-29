using AngleSharp.Dom;
using Crawlstone.Engine.Content.Dom;
using Crawlstone.Engine.Content.Options;
using Crawlstone.Engine.Content.Pipeline;
using ReverseMarkdown;

namespace Crawlstone.Engine.Content.Markdown;

/// <summary>
/// Writes a cleaned DOM as GitHub flavored Markdown.
/// </summary>
public static class MarkdownWriter
{
    private const string Part = "Markdown";

    public static string? Write(IElement body, ContentOptions options, PageBudget budget)
    {
        var copy = (IElement)body.Clone();
        MarkdownParts.Remove(copy, options, budget.Token);
        MarkdownPreparation.Prepare(copy, budget);
        if (budget.Written(Part, copy.WriteInnerHtml) is not { } html) return null;
        if (!budget.Fits(Part, html.Length + LineStarts.LengthOf(copy, budget.Token))) return null;

        var converter = CreateConverter(budget.Token);
        var document = converter.Parse(html);
        var markdown = converter.Render(document);
        return budget.Fits(Part, markdown.Length)
            ? MarkdownText.Tidy(LiteralText.Restore(markdown))
            : null;
    }

    private static Converter CreateConverter(CancellationToken cancellationToken)
    {
        var converter = new Converter();
        var config = converter.Config;
        config.GithubFlavored = true;
        config.Formatting.RemoveComments = true;
        config.Links.SmartHref = true;
        config.Formatting.EscapeLineStarts = true;
        config.Tags.Unknown = Config.UnknownTagsOption.Bypass;
        config.Tables.CellListHandling = Config.TableCellListHandlingOption.InlineText;

        // The converter takes no token: it asks this filter about every element, which is where it stops
        config.Html.ElementFilters.Add(_ => Excluded(cancellationToken));

        converter.RegisterReader("ul", new TightListReader(isOrdered: false));
        converter.RegisterReader("ol", new TightListReader(isOrdered: true));

        return converter;
    }

    private static bool Excluded(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return false;
    }
}
