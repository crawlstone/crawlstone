using AngleSharp.Dom;
using Crawlstone.Engine.Features.Content.Dom;

namespace Crawlstone.Engine.Features.Content.Cleaning;

/// <summary>
/// Rewrites every code block to plain text with its language, without line numbers or copy buttons.
/// </summary>
public static class CodeBlocks
{
    private static readonly string[] Gutters =
        ["line-number", "line-numbers-rows", "linenos", "lineno", "gutter", "rouge-gutter", "hljs-ln-numbers"];

    public static void Normalize(IElement body, CancellationToken cancellationToken)
    {
        var blocks = body
            .Elements(cancellationToken)
            .Where(element => element.LocalName == "pre")
            .Outermost();
        var languages = new CodeLanguage();

        foreach (var block in blocks)
        {
            Normalize(block, languages.Of(block), cancellationToken);
        }
    }

    // The same code once for each color theme of the page, of which one shows
    private static void DropRepeated(IElement block)
    {
        var codes = block.Children
            .Where(child => child.LocalName == "code")
            .ToList();
        if (codes.Count < 2) return;

        var texts = new HashSet<string>(StringComparer.Ordinal);

        foreach (var code in codes)
        {
            // With one line break at most it may be a line of its own, and a program repeats those
            var isWhole = code.TextContent.Count(character => character == '\n') > 1 || code.HasAttribute("data-theme");
            if (isWhole && !texts.Add(code.TextContent)) code.Remove();
        }
    }

    private static void Normalize(IElement block, string? language, CancellationToken cancellationToken)
    {
        foreach (var element in block.Elements(cancellationToken))
        {
            if (element.LocalName == "button" || Gutters.Any(element.HasClass)) element.Remove();
        }

        DropRepeated(block);
        var code = block.Owner!.CreateElement("code");
        if (language is not null) code.ClassName = "language-" + language;

        // A first line break belongs to the markup, trailing space to nobody
        code.TextContent = CodeText.Of(block, cancellationToken).TrimStart('\r', '\n').TrimEnd();
        block.TextContent = "";
        block.AppendChild(code);
    }
}
