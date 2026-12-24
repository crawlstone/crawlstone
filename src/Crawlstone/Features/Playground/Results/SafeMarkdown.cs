using Crawlstone.Engine.Features;
using Markdig;
using Markdig.Renderers;
using Markdig.Syntax;

namespace Crawlstone.Features.Playground.Results;

/// <summary>
/// Markdown of a fetched page as HTML of Crawlstone's own making: no element or attribute of the page gets through, no
/// address but a web or mail address becomes a link, and nothing is loaded from the page's site.
/// </summary>
internal static class SafeMarkdown
{
    // Below the page's own headings
    private const int HeadingShift = 2;

    private const int LowestHeading = 6;

    // The address of a link is written for each of its uses, so a small text can become a huge page
    private const int MaxHtmlLength = 2_000_000;

    // A table pads each row to its widest, before anything is written
    private const int MaxTableCells = 20_000;

    // Markdig may copy the address and title of a reference for each link that uses it, already as it parses
    private const int MaxCopiedLength = 20_000_000;

    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UsePipeTables()
        .DisableHtml()
        .Build();

    /// <summary>The HTML, or null for markdown that is nested too deep or would grow too large.</summary>
    public static string? Render(string markdown)
    {
        if (CellsOf(markdown) > MaxTableCells || CopiesOf(markdown) > MaxCopiedLength) return null;

        try
        {
            var document = Markdown.Parse(markdown, Pipeline);
            Lower(document);

            return Write(document);
        }
        catch (Exception exception) when (exception is ArgumentException or OutputTooLongException)
        {
            // The first is Markdig's word for blocks or inlines nested too deep
            return null;
        }
    }

    // The most cells a table over all lines could be padded to
    private static long CellsOf(string markdown)
    {
        long rows = 0;
        long widest = 0;

        foreach (var line in LinesOf(markdown))
        {
            var bars = line.AsSpan().Count('|');
            if (bars == 0) continue;

            rows++;
            widest = Math.Max(widest, bars);
        }

        return rows * widest;
    }

    // The longest definition, which ends at an empty line at the latest, as often as anything could use it
    private static long CopiesOf(string markdown)
    {
        long uses = markdown.AsSpan().Count('[');
        long longest = 0;
        long current = 0;

        foreach (var line in LinesOf(markdown))
        {
            if (line.AsSpan().Trim(" \t").IsEmpty) current = 0;
            else if (current > 0 || line.Contains("]:", StringComparison.Ordinal)) current += line.Length;

            longest = Math.Max(longest, current);
        }

        return uses * longest;
    }

    // As Markdig splits them: .NET knows more line ends and blanks, behind which a definition could hide its length
    private static string[] LinesOf(string markdown) =>
        markdown
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Split('\n');

    private static void Lower(MarkdownDocument document)
    {
        foreach (var heading in document.Descendants<HeadingBlock>())
        {
            heading.Level = Math.Min(heading.Level + HeadingShift, LowestHeading);
        }
    }

    private static string Write(MarkdownDocument document)
    {
        using var writer = new BoundedWriter(MaxHtmlLength);
        var renderer = new HtmlRenderer(writer);
        Pipeline.Setup(renderer);
        renderer.ObjectRenderers.ReplaceOrAdd<Markdig.Renderers.Html.Inlines.LinkInlineRenderer>(new SafeLinks());
        renderer.ObjectRenderers.ReplaceOrAdd<Markdig.Renderers.Html.Inlines.AutolinkInlineRenderer>(
            new SafeAutolinks());

        renderer.Render(document);

        return writer.ToString();
    }
}
