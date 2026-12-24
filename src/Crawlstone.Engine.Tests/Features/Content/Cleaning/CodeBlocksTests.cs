using Crawlstone.Engine.Features.Content.Cleaning;
using Crawlstone.Engine.Features.Content.Dom;

namespace Crawlstone.Engine.Tests.Features.Content.Cleaning;

public class CodeBlocksTests : UnitTestBase
{
    [Theory]
    [InlineData("<pre class=\"lang-py\">a</pre>", "py")]
    [InlineData("<pre><code class=\"language-CSharp\">a</code></pre>", "csharp")]
    [InlineData("<div class=\"highlight-source-shell\"><pre>a</pre></div>", "shell")]
    [InlineData("<div class=\"highlight-python notranslate\"><div class=\"highlight\"><pre>a</pre></div></div>", "python")]
    [InlineData("<pre class=\"brush: js\">a</pre>", "js")]
    [InlineData("<div data-lang=\"go\"><pre>a</pre></div>", "go")]
    [InlineData("<div class=\"highlight-default\"><pre>a</pre></div>", "")]
    public void Given_A_Named_Language_It_Stands_On_The_Code(string html, string language)
    {
        // Act
        var code = CodeOf(html);

        // Assert
        code.ClassName.Should().Be(language.Length == 0 ? "" : "language-" + language);
    }

    [Theory]
    [InlineData("<pre>a\n\n    b  c\n\td</pre>", "a\n\n    b  c\n\td")]
    [InlineData("<pre><code data-theme=dark><i>a</i></code><code data-theme=light>a</code></pre>", "a")]
    [InlineData("<pre><code><i>a</i>\nb\nc</code><code>a\nb\nc</code></pre>", "a\nb\nc")]
    [InlineData("<pre><code>if a:\n</code><code>  x()\n</code><code>if b:\n</code><code>  x()\n</code></pre>",
        "if a:\n  x()\nif b:\n  x()")]
    [InlineData("<pre>a<div>b\n  c</div>d</pre>", "a\nb\n  c\nd")]
    [InlineData("<pre>a<br>  b</pre>", "a\n  b")]
    [InlineData("<pre><div>a</div><div></div><div>  b</div></pre>", "a\n\n  b")]
    [InlineData("<pre><span class=\"line\">a</span>\n<span class=\"line\">b</span></pre>", "a\nb")]
    [InlineData("<pre><span class=\"lineno\">1</span>a\n<button>Copy</button></pre>", "a")]
    [InlineData("<pre><table><tr><td class=\"gutter\">1</td><td>a</td></tr><tr><td class=\"gutter\">2</td><td>b</td></tr></table></pre>",
        "a\nb")]
    public void Given_A_Layout_Of_Lines_The_Text_Keeps_Its_Whitespace(string html, string expected)
    {
        // Act
        var code = CodeOf(html);

        // Assert
        code.TextContent.Should().Be(expected);
    }

    private AngleSharp.Dom.IElement CodeOf(string html)
    {
        var document = HtmlDom.Parse(html, Ct);
        CodeBlocks.Normalize(document.Body!, Ct);

        return document.QuerySelector("pre > code")!;
    }
}
