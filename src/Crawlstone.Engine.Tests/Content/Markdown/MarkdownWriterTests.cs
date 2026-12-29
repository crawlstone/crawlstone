using Crawlstone.Engine.Content.Dom;
using Crawlstone.Engine.Content.Markdown;
using Crawlstone.Engine.Content.Options;
using Crawlstone.Engine.Content.Pipeline;

namespace Crawlstone.Engine.Tests.Content.Markdown;

// One case per kind of element
public class MarkdownWriterTests : UnitTestBase
{
    [Theory]
    [InlineData("<h2>A<br>b</h2><h3> </h3><p>x</p>", "## A b\n\nx\n")]
    [InlineData("<p><a href=\"https://e.test/a\" title=\"T\">the [a]</a></p>",
        "[the \\[a\\]](https://e.test/a \"T\")\n")]
    [InlineData("<p><a href=\"https://e.test/a\" aria-label=\"Next\"></a></p>", "[Next](https://e.test/a)\n")]
    [InlineData("<p>a\u200Bb <a href=\"https://e.test/a\">c\u200Fd</a></p>", "a\u200Bb [cd](https://e.test/a)\n")]
    [InlineData("<p>x<a href=\"https://e.test/a\"></a></p>", "x\n")]
    [InlineData("<a href=\"https://e.test/a\"><h3>Title</h3><p>Words</p></a>",
        "### [Title](https://e.test/a)\n\nWords\n")]
    [InlineData("<p>in<a href=\"https://e.test/a\"> copies </a>or</p>", "in [copies](https://e.test/a) or\n")]
    [InlineData("<p><a href=\"https://e.test/a\">A</a><a href=\"https://e.test/b\">B</a></p>",
        "[A](https://e.test/a) [B](https://e.test/b)\n")]
    [InlineData("<a href=\"https://e.test/a\"><div><img src=\"https://e.test/i.png\" alt=\"Pump\"></div></a>",
        "[![Pump](https://e.test/i.png)](https://e.test/a)\n")]
    [InlineData("<a href=\"https://e.test/a\"><div><img src=\"https://e.test/i.png\" alt=\"\" title=\"P\"></div><i>Blue</i> <i>$5</i></a>",
        "[![](https://e.test/i.png \"P\") Blue $5](https://e.test/a)\n")]
    [InlineData("<figure><img src=\"https://e.test/i.png\" alt=\"Pump\"><figcaption>By <a href=\"https://e.test/a\">A</a>"
        + "</figcaption></figure>", "![Pump](https://e.test/i.png)\n\nBy [A](https://e.test/a)\n")]
    [InlineData("<p><img src=\"https://e.test/i.png\" alt=\"An image\"></p>", "![An image](https://e.test/i.png)\n")]
    [InlineData("<p><a href=\"https://e.test/a\">one<br><br>two</a></p>", "[one two](https://e.test/a)\n")]
    [InlineData("<p><a href=\"https://e.test/a\" title=\"one\n\ntwo\">x</a></p>", "[x](https://e.test/a \"one two\")\n")]
    [InlineData("<p><img src=\"https://e.test/i.png\" alt=\"one\n\ntwo\"></p>", "![one two](https://e.test/i.png)\n")]
    public void Given_Headings_Links_And_Images_They_Are_Written(string html, string expected)
    {
        // Act
        var markdown = Written(html);

        // Assert
        markdown.Should().Be(expected);
    }

    [Theory]
    [InlineData("<pre><code class=\"language-py\">a\n\n\n\n  b  </code></pre>", "```py\na\n\n\n\n  b  \n```\n")]
    [InlineData("<pre><code>```</code></pre>", "````\n```\n````\n")]
    [InlineData("<p><code>a ` *b*</code></p>", "``a ` *b*``\n")]
    [InlineData("<div class=\"highlight-default\"><pre><code>a</code></pre></div>", "```\na\n```\n")]
    [InlineData("<a href=\"https://e.test/a\"><pre><code>a\nb</code></pre></a>", "```\na\nb\n```\n")]
    [InlineData("<b><pre><code>a\nb</code></pre></b>", "```\na\nb\n```\n")]
    [InlineData("<h3><pre><code>a\nb</code></pre></h3>", "### `a b`\n")]
    [InlineData("<p><code>a<br>b</code></p>", "`a b`\n")]
    [InlineData("<p><code>a``b</code></p><p>c</p><hr><hr>", "```a``b```\n\nc\n\n***\n\n***\n")]
    public void Given_Code_It_Keeps_Its_Whitespace_And_Signs(string html, string expected)
    {
        // Act
        var markdown = Written(html);

        // Assert
        markdown.Should().Be(expected);
    }

    [Theory]
    [InlineData("<table><thead><tr><th>A</th><th>B</th></tr></thead><tr><td>1|2</td><td>x<br>y</td></tr></table>",
        "| A | B |\n| --- | --- |\n| 1\\|2 | x<br>y |\n")]
    [InlineData("<table><tr><td rowspan=2>k</td><td>v</td></tr><tr><td>w</td></tr></table>",
        "|  |  |\n| --- | --- |\n| k | v |\n| k | w |\n")]
    [InlineData("<table><tr><th colspan=2>head</th></tr><tr><td>1</td><td>2</td></tr></table>",
        "| head |  |\n| --- | --- |\n| 1 | 2 |\n")]
    [InlineData("<table><tr><th>A</th><th>B</th></tr><tr><td><p>one</p><p>two</p></td><td><pre>x\ny</pre></td></tr></table>",
        "| A | B |\n| --- | --- |\n| one<br>two | `x`<br>`y` |\n")]
    [InlineData("<table><tr><th>A</th><th>B</th></tr><tr><td> </td><td></td></tr><tr><td><code>\nx\n</code></td><td></td></tr>"
        + "</table>", "| A | B |\n| --- | --- |\n| `x` |  |\n")]
    [InlineData("<table><tr><td>Note</td><td>Mind the step.</td></tr></table>", "Note\n\nMind the step.\n")]
    [InlineData("<table><tr><th>Area</th><td>604 km</td></tr><tr><td colspan=2><h3>More</h3></td></tr></table>",
        "**Area** 604 km\n\n### More\n")]
    [InlineData("<table><tr><th>Area <a href=\"https://e.test/a\">a</a></th><td>604</td></tr><tr><td colspan=2><h3>M</h3></td></tr></table>",
        "**Area [a](https://e.test/a)** 604\n\n### M\n")]
    [InlineData("<table role=presentation><tr><td><p>left</p></td><td><p>right</p></td></tr></table>",
        "left\n\nright\n")]
    [InlineData("<table><tr><td><table><tr><th>A</th></tr><tr><td>1</td></tr></table></td><td>side</td></tr></table>",
        "| A |\n| --- |\n| 1 |\n\nside\n")]
    [InlineData("<table><tr><td><a href=\"https://e.test/\">menu</a></td><td><h1>T</h1><p>words</p></td></tr></table>",
        "[menu](https://e.test/)\n\n# T\n\nwords\n")]
    [InlineData("<table><tr></tr><tr><th>A</th><th>B</th></tr><tr><td>1</td><td>2</td></tr></table>",
        "| A | B |\n| --- | --- |\n| 1 | 2 |\n")]
    [InlineData("<table><tr><th>A</th><th>B</th></tr><tr><td><ul>one <b>two</b><li>three</li></ul></td><td>x</td></tr></table>",
        "| A | B |\n| --- | --- |\n| \\- one **two**<br>\\- three | x |\n")]
    public void Given_A_Table_It_Is_Written_With_Full_Rows(string html, string expected)
    {
        // Act
        var markdown = Written(html);

        // Assert
        markdown.Should().Be(expected);
    }

    [Theory]
    [InlineData("<ol start=4><li><p>one</p></li><li>two<ul><li>in</li></ul></li></ol>",
        "4. one\n5. two\n   - in\n")]
    [InlineData("<ul><li><input type=checkbox checked> done</li><li><input type=checkbox> open</li></ul>",
        "- [x] done\n- [ ] open\n")]
    [InlineData("<ul><li><label><input type=checkbox checked> done</label></li></ul>", "- [x] done\n")]
    [InlineData("<dl><dt>Term</dt><dd><p>First.</p><p>Second.</p></dd></dl>", "**Term**\n\nFirst.\n\nSecond.\n")]
    [InlineData("<details><summary>Why?</summary><p>Because.</p></details>", "**Why?**\n\nBecause.\n")]
    public void Given_Lists_And_Definitions_Their_Structure_Is_Kept(string html, string expected)
    {
        // Act
        var markdown = Written(html);

        // Assert
        markdown.Should().Be(expected);
    }

    [Theory]
    [InlineData("<blockquote><p>q</p></blockquote>", "> q\n")]
    [InlineData("<p>H<sub>2</sub>O, <kbd>Esc</kbd>, <mark>new</mark></p>", "H₂O, Esc, new\n")]
    [InlineData("<p>10<sup>-6</sup> m, 1<sup>st</sup>, x<sup><a href=\"https://e.test/#1\">[1]</a></sup></p>",
        "10⁻⁶ m, 1st, x[\\[1\\]](https://e.test/#1)\n")]
    [InlineData("<p>a < b, Map&lt;K>, c > d</p><p>> no quote</p>", "a < b, Map\\<K>, c > d\n\n\\> no quote\n")]
    [InlineData("<p>snake_case_name, _x_, https://e.test/a_b_*c*</p>", "snake_case_name, \\_x\\_, https://e.test/a_b_*c*\n")]
    [InlineData("<p><span class=\"crawlstone-formula\">$a_1*b_2$</span></p>", "$a_1*b_2$\n")]
    [InlineData("<p><span class=\"crawlstone-formula\">$\\frac{1}{2} &amp; a&lt;b, 0 &lt; x \\\\$</span></p>",
        "$\\frac{1}{2} & a\\lt b, 0 < x \\\\$\n")]
    [InlineData("<p><img src=\"https://e.test/i.png\" alt=\"\uFDD5\uFDD4x\uFDD5\"></p>", "![x](https://e.test/i.png)\n")]
    [InlineData("<p><span class=\"math notranslate\">\\(x_{i}^{*}\\)</span></p>", "\\(x_{i}^{*}\\)\n")]
    [InlineData("<p>see [x](https://e.test/) and ![y](z), a [1]: c</p><p>[N]: b</p>",
        "see [x\\](https://e.test/) and ![y\\](z), a [1]: c\n\n[N\\]: b\n")]
    [InlineData("<p><span class=\"crawlstone-formula\">$F[f](x)$</span></p>", "$F[f] (x)$\n")]
    [InlineData("<p>[x]<b></b>(javascript:a)</p>", "[x\\](javascript:a)\n")]
    [InlineData("<p>a \uFDD0 b <code>\uFDD1</code></p>", "a b ``\n")]
    [InlineData("<p><code>f(a,\n   <a href=\"https://e.test/\">b</a>)</code></p>", "`f(a, b)`\n")]
    [InlineData("<h4><span><i>amount</i></span><span>integer</span></h4>", "#### *amount* integer\n")]
    [InlineData("<p><span class=\"n\">Width</span><span class=\"v\">80 cm</span></p>", "Width 80 cm\n")]
    [InlineData("<ol start=2><li><b>2.</b> Dig</li><li><p>3.</p><p>Drink</p></li><li><b>9.</b> x</li></ol>",
        "2. Dig\n3. Drink\n4. **9.** x\n")]
    [InlineData("<span id=body><h2>Wells</h2><p>One.</p><ul><li>Two</li></ul></span>", "## Wells\n\nOne.\n\n- Two\n")]
    [InlineData("<p>two<span class=\"n\">1</span><span class=\"t\">Choose</span></p>", "two1 Choose\n")]
    [InlineData("<p><strong>a</strong><b>b</b> <em> c </em>d</p>", "**ab** *c* d\n")]
    [InlineData("<p>1. no list</p><p># no heading</p>", "1\\. no list\n\n\\# no heading\n")]
    [InlineData("<b id=\"docs-internal-guid-1\"><p>One.</p><h2>Two</h2><ul><li>Three</li></ul></b>",
        "One.\n\n## Two\n\n- Three\n")]
    [InlineData("<em><p>One.</p><p>Two.</p></em>", "One.\n\nTwo.\n")]
    [InlineData("<strong><div><p>One.</p></div></strong>", "**One.**\n")]
    [InlineData("<del><p>One.</p><p>Two.</p></del>", "~~One. Two.~~\n")]
    public void Given_Quotes_Emphasis_And_Text_They_Read_As_Written(string html, string expected)
    {
        // Act
        var markdown = Written(html);

        // Assert
        markdown.Should().Be(expected);
    }

    [Theory]
    [InlineData("<p>a <img src=\"https://e.test/i.png\" alt=\"\"> b</p>", "a b\n")]
    [InlineData("<p>a</p><a href=\"https://e.test/a\"><img src=\"https://e.test/i.png\" alt=\" \"></a>", "a\n")]
    [InlineData("<a href=\"https://e.test/a\" aria-label=Next><img src=\"https://e.test/i.png\" alt=\"\"></a>",
        "[Next](https://e.test/a)\n")]
    public void Given_An_Image_Without_A_Word_About_It_It_Is_Decoration(string html, string expected)
    {
        // Act
        var markdown = Written(html);

        // Assert
        markdown.Should().Be(expected);
    }

    [Theory]
    [InlineData("<img src=\"https://e.test/i.png\">")]
    [InlineData("<img src=\"https://e.test/i.png\" alt=\"\" title=\"A pump\">")]
    [InlineData("<figure><img src=\"https://e.test/i.png\" alt=\"\"><figcaption>A pump</figcaption></figure>")]
    public void Given_An_Image_With_A_Title_Or_A_Caption_Or_No_Alternative_At_All_It_Stays(string html)
    {
        // Act
        var markdown = Written(html);

        // Assert
        markdown.Should().Contain("(https://e.test/i.png");
    }

    [Fact]
    public void Given_A_Column_Span_Past_All_Cells_It_Adds_No_Columns()
    {
        // Act
        var markdown = Written("<table><tr><th>A</th><th>B</th></tr><tr><td colspan=100>all</td></tr></table>");

        // Assert
        markdown.Should().Be("| A | B |\n| --- | --- |\n| all |  |\n");
    }

    [Fact]
    public void Given_A_Cell_Beside_And_Below_Spans_It_Stands_In_The_Next_Free_Column()
    {
        // Arrange
        const string html = "<table><tr><th>A</th><th>B</th><th>C</th><th>D</th></tr>"
            + "<tr><td>1</td><td colspan=2 rowspan=2>2</td><td>3</td></tr><tr><td>4</td><td>5</td></tr></table>";

        // Act
        var markdown = Written(html);

        // Assert
        markdown.Should().EndWith("| 1 | 2 |  | 3 |\n| 4 | 2 |  | 5 |\n");
    }

    [Fact]
    public void Given_A_Table_Too_Large_To_Line_Up_Its_Cells_Are_Written_As_Text()
    {
        // Arrange
        var wide = string.Concat(Enumerable.Range(0, 1_000).Select(number => $"<td>w{number}</td>"));
        var tall = string.Concat(Enumerable.Range(0, 1_000).Select(number => $"<tr><td>l{number}</td></tr>"));
        var document = HtmlDom.Parse($"<table><tr>{wide}</tr>{tall}</table>", Ct);
        var budget = new PageBudget(Ct);

        // Act
        var markdown = MarkdownWriter.Write(document.Body!, new ContentOptions(), budget);

        // Assert
        markdown.Should().StartWith("w0\n\nw1\n\n");
        markdown.Should().EndWith("l999\n");
        budget.Warnings.Should().ContainSingle();
    }

    [Fact]
    public void Given_A_Table_Of_Huge_Spans_It_Stays_Small()
    {
        // Arrange
        var rows = string.Concat(Enumerable.Repeat("<tr><td colspan=100000 rowspan=100000>x</td></tr>", 2_000));

        // Act
        var markdown = Written($"<table>{rows}</table>");

        // Assert
        markdown.Length.Should().BeLessThan(2_000_000);
    }

    [Fact]
    public void Given_Lists_Nested_Hundreds_Deep_The_Indentation_Stays_Bounded()
    {
        // Arrange
        var html = string.Concat(Enumerable.Repeat("<ul><li>x", 250));

        // Act
        var markdown = Written(html);

        // Assert
        markdown.Split('\n').Max(line => line.Length).Should().BeLessThan(40);
    }

    [Fact]
    public void Given_A_Cancelled_Token_The_Converter_Stops()
    {
        // Arrange
        var document = HtmlDom.Parse("<p>x</p>", Ct);
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();

        // Act
        var write = () => MarkdownWriter.Write(
            document.Body!, new ContentOptions(), new PageBudget(cancelled.Token));

        // Assert
        write.Should().Throw<OperationCanceledException>();
    }

    private string Written(string html)
    {
        var document = HtmlDom.Parse(html, Ct);

        return MarkdownWriter.Write(document.Body!, new ContentOptions(), new PageBudget(Ct))!;
    }
}
