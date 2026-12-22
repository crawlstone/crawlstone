using Markdig;
using Markdig.Renderers;
using Markdig.Syntax;

namespace Flint.Features.Playground.Results;

/// <summary>
/// Markdown of a fetched page as HTML of Flint's own making: no element or attribute of the page gets through, no
/// address but a web or mail address becomes a link, and nothing is loaded from the page's site.
/// </summary>
internal static class SafeMarkdown
{
    // Below the page's own headings
    private const int HeadingShift = 2;

    private const int LowestHeading = 6;

    // A table pads each row to its widest, so a small text can become a huge page
    private const int MaxHtmlLength = 2_000_000;

    private const int MaxTableCells = 20_000;

    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UsePipeTables()
        .DisableHtml()
        .Build();

    /// <summary>The HTML, or null for markdown that is nested too deep or would grow too large.</summary>
    public static string? Render(string markdown)
    {
        if (CellsOf(markdown) > MaxTableCells) return null;

        try
        {
            var document = Markdown.Parse(markdown, Pipeline);
            Lower(document);

            return Write(document);
        }
        catch (ArgumentException)
        {
            // Markdig's word for blocks or inlines nested too deep
            return null;
        }
    }

    // The most cells a table over all lines could be padded to
    private static long CellsOf(string markdown)
    {
        long rows = 0;
        long widest = 0;

        foreach (var line in markdown.AsSpan().EnumerateLines())
        {
            var bars = line.Count('|');
            if (bars == 0) continue;

            rows++;
            widest = Math.Max(widest, bars);
        }

        return rows * widest;
    }

    private static void Lower(MarkdownDocument document)
    {
        foreach (var heading in document.Descendants<HeadingBlock>())
        {
            heading.Level = Math.Min(heading.Level + HeadingShift, LowestHeading);
        }
    }

    private static string? Write(MarkdownDocument document)
    {
        using var writer = new StringWriter();
        var renderer = new HtmlRenderer(writer);
        Pipeline.Setup(renderer);
        renderer.ObjectRenderers.ReplaceOrAdd<Markdig.Renderers.Html.Inlines.LinkInlineRenderer>(new SafeLinks());
        renderer.ObjectRenderers.ReplaceOrAdd<Markdig.Renderers.Html.Inlines.AutolinkInlineRenderer>(
            new SafeAutolinks());

        renderer.Render(document);
        var html = writer.ToString();

        return html.Length > MaxHtmlLength
            ? null
            : html;
    }
}
