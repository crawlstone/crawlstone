using AngleSharp.Dom;
using Flint.Features.Content.Dom;
using ReverseMarkdown;
using ReverseMarkdown.Dom;

namespace Flint.Features.Content.Markdown;

// GitHub flavored Markdown from a cleaned DOM
public static class MarkdownWriter
{
    private const string Part = "Markdown";

    public static string? Write(IElement body, PageBudget budget)
    {
        var copy = (IElement)body.Clone();
        MarkdownPreparation.Prepare(copy, budget);
        if (budget.Written(Part, copy.WriteInnerHtml) is not { } html) return null;
        if (!budget.Fits(Part, html.Length + LineStarts.LengthOf(copy, budget.Token))) return null;

        var converter = CreateConverter(budget.Token);
        var document = converter.Parse(html);

        // A list whose items hold blank lines between them reads as paragraphs, not as a list
        foreach (var list in document.Descendants().OfType<MdList>())
        {
            list.Tight = true;
        }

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

        return converter;
    }

    private static bool Excluded(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return false;
    }
}
