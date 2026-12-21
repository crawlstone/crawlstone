using AngleSharp.Dom;
using Flint.Features.Content.Dom;

namespace Flint.Features.Content.Cleaning;

// Every code block becomes <pre><code class="language-x">plain text, without line numbers or copy buttons
public static class CodeBlocks
{
    private static readonly string[] Gutters =
        ["line-number", "line-numbers-rows", "linenos", "lineno", "gutter", "rouge-gutter", "hljs-ln-numbers"];

    public static void Normalize(IElement body, CancellationToken cancellationToken)
    {
        var blocks = body
            .Elements(cancellationToken)
            .Where(element => element.LocalName == "pre")
            .ToList();

        foreach (var block in blocks)
        {
            Normalize(block, CodeLanguage.Of(block), cancellationToken);
        }
    }

    private static void Normalize(IElement block, string? language, CancellationToken cancellationToken)
    {
        foreach (var element in block.Elements(cancellationToken))
        {
            if (element.LocalName == "button" || Gutters.Any(element.HasClass)) element.Remove();
        }

        var code = block.Owner!.CreateElement("code");
        if (language is not null) code.ClassName = "language-" + language;

        // A first line break belongs to the markup, trailing space to nobody
        code.TextContent = CodeText.Of(block, cancellationToken).TrimStart('\r', '\n').TrimEnd();
        block.TextContent = "";
        block.AppendChild(code);
    }
}
