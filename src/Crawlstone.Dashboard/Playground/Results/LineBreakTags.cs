using Markdig;
using Markdig.Helpers;
using Markdig.Parsers;
using Markdig.Parsers.Inlines;
using Markdig.Renderers;
using Markdig.Syntax.Inlines;

namespace Crawlstone.Dashboard.Playground.Results;

// Reads `<br>`, the one way to break a line within a table's cell, while all other HTML stays text
internal sealed class LineBreakTags : InlineParser, IMarkdownExtension
{
    private const string Written = "<br />";

    private static readonly string[] Tags = ["<br>", "<br/>", Written];

    public LineBreakTags() => OpeningCharacters = ['<'];

    public override bool Match(InlineProcessor processor, ref StringSlice slice)
    {
        foreach (var tag in Tags)
        {
            if (!slice.MatchLowercase(tag)) continue;

            // Markdig's own line break would end a table's row
            processor.Inline = new HtmlInline(Written);

            slice.Start += tag.Length;
            return true;
        }

        return false;
    }

    public void Setup(MarkdownPipelineBuilder pipeline) =>
        pipeline.InlineParsers.InsertBefore<AutolinkInlineParser>(this);

    public void Setup(MarkdownPipeline pipeline, IMarkdownRenderer renderer)
    {
        // Markdig writes the tag as it is
    }
}
