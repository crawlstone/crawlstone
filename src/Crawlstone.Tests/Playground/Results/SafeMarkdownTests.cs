using System.Text;
using AngleSharp.Html.Parser;
using Crawlstone.Dashboard.Playground.Results;

namespace Crawlstone.Tests.Playground.Results;

public class SafeMarkdownTests : UnitTestBase
{
    private static readonly string[] AllowedAttributes = ["href", "target", "rel", "class", "style", "start"];

    [Theory]
    [InlineData("<script>alert(1)</script>")]
    [InlineData("a <img src=x onerror=alert(1)> b")]
    [InlineData("<svg/onload=alert(1)>")]
    [InlineData("<iframe src='https://a.example'></iframe>")]
    [InlineData("<style>* { display: none }</style>")]
    [InlineData("```\"><script>alert(1)</script>\ncode\n```")]
    [InlineData("[a](https://a.example/\"onmouseover=\"alert(1))")]
    [InlineData("[a](https://a.example '\"><script>alert(1)</script>')")]
    [InlineData("| a |\n|---|\n| <img src=x onerror=alert(1)> |")]
    [InlineData("# <a href=\"javascript:alert(1)\">a</a>")]
    [InlineData("&lt;script&gt;alert(1)&lt;/script&gt;")]
    [InlineData("[a]: https://a.example \"<script>\"\n\n[a]")]
    public void Given_Markup_Of_The_Page_None_Of_It_Becomes_An_Element(string markdown)
    {
        // Act
        var html = SafeMarkdown.Render(markdown)!;
        var elements = new HtmlParser().ParseDocument(html).Body!.QuerySelectorAll("*").ToList();
        var attributes = elements.SelectMany(element => element.Attributes).Select(attribute => attribute.Name);

        // Assert
        elements.Should().NotContain(element => element.LocalName == "script" || element.LocalName == "img");
        elements.Should().NotContain(element => element.LocalName == "svg" || element.LocalName == "iframe");
        elements.Should().NotContain(element => element.LocalName == "style");
        attributes.Should().BeSubsetOf(AllowedAttributes);
    }

    [Theory]
    [InlineData("[a](javascript:alert(1))")]
    [InlineData("[a](JaVaScRiPt:alert(1))")]
    [InlineData("[a](java&#10;script:alert(1))")]
    [InlineData("[a](data:text/html,<script>alert(1)</script>)")]
    [InlineData("[a](vbscript:x)")]
    [InlineData("[a](/settings)")]
    [InlineData("[a](//a.example)")]
    [InlineData("[a](file:///etc/passwd)")]
    [InlineData("<javascript:alert(1)>")]
    [InlineData("![a](javascript:alert(1))")]
    public void Given_An_Address_That_Is_No_Web_Page_There_Is_No_Link(string markdown)
    {
        // Act
        var html = SafeMarkdown.Render(markdown);

        // Assert
        html.Should().NotContain("<a ");
    }

    [Fact]
    public void Given_A_Link_It_Opens_Apart_And_Tells_Nobody_Where_From()
    {
        // Act
        var html = SafeMarkdown.Render("[Preise](https://a.example/x?a=1&b=2)");

        // Assert
        html.Should().Contain(
            "<a href=\"https://a.example/x?a=1&amp;b=2\" target=\"_blank\" rel=\"noopener noreferrer\">Preise</a>");
    }

    [Fact]
    public void Given_An_Image_It_Is_A_Link_And_Never_Loaded()
    {
        // Act
        var html = SafeMarkdown.Render("![Ein Bild](https://a.example/a.png)");

        // Assert
        html.Should().Contain("Image: Ein Bild</a>");
        html.Should().NotContain("<img");
    }

    [Fact]
    public void Given_An_Image_Within_A_Link_There_Is_One_Link()
    {
        // Act
        var html = SafeMarkdown.Render("[![Bild](https://a.example/a.png)](https://b.example/)")!;

        // Assert
        html.Split("<a ").Should().HaveCount(2);
        html.Should().Contain("https://b.example/");
    }

    [Theory]
    [InlineData("| a |\n|---|\n| Wien<br>Wean |")]
    [InlineData("Wien<br/>Wean")]
    [InlineData("Wien<BR />Wean")]
    public void Given_A_Line_Break_As_A_Tag_The_Line_Breaks(string markdown)
    {
        // Act
        var html = SafeMarkdown.Render(markdown)!.Replace("\n", "");

        // Assert
        html.Should().Contain("Wien<br />Wean");
    }

    [Theory]
    [InlineData("`<br>`")]
    [InlineData("<br onclick=alert(1)>")]
    public void Given_Code_Or_A_Tag_With_More_In_It_It_Stays_Text(string markdown)
    {
        // Act
        var html = SafeMarkdown.Render(markdown);

        // Assert
        html.Should().Contain("&lt;br");
    }

    [Fact]
    public void Given_Struck_Out_Text_It_Is_Struck_Out()
    {
        // Act
        var html = SafeMarkdown.Render("~~alt~~ ~neu~");

        // Assert
        html.Should().Contain("<del>alt</del> ~neu~");
    }

    [Fact]
    public void Given_A_Heading_It_Stands_Below_Those_Of_The_Page()
    {
        // Act
        var html = SafeMarkdown.Render("# Eins\n\n###### Sechs");

        // Assert
        html.Should().Contain("<h3>Eins</h3>");
        html.Should().Contain("<h6>Sechs</h6>");
    }

    [Theory]
    [InlineData("> ")]
    [InlineData("- ")]
    [InlineData("[")]
    [InlineData("![")]
    [InlineData("*a")]
    [InlineData("_a _")]
    [InlineData("`a``")]
    [InlineData("<a")]
    [InlineData("|")]
    [InlineData("a|b\n-|-\n")]
    [InlineData("- a\n")]
    [InlineData("[a]: b\n")]
    [InlineData("[a](")]
    [InlineData("&amp;")]
    [InlineData("<br>")]
    [InlineData("~~a")]
    [InlineData("~~a~~")]
    public void Given_Hostile_Repetition_It_Ends_Soon(string piece)
    {
        // Arrange
        var markdown = new StringBuilder().Insert(0, piece, ShownText.MaxLength / piece.Length).ToString();

        // Act
        var html = ThreadWork.Within(Timeouts.LinearWork, () => SafeMarkdown.Render(markdown));

        // Assert
        (html?.Length ?? 0).Should().BeLessThan(2_000_001);
    }

    [Theory]
    [InlineData(4_000, "", "", "[x] ")]
    [InlineData(100_000, "", "", "[x] ")]
    [InlineData(150_000, "", "", "[x] ")]
    [InlineData(100_000, "&amp;", "", "[x] ")]
    [InlineData(20_000, "&amp;", "", "[x].")]
    [InlineData(400, "&amp;", "", "[x].")]
    [InlineData(100_000, "&amp;", "", "![x] ")]
    [InlineData(1, "", " \"&amp;", "[x] ")]
    [InlineData(1, "", " \"&amp;\u2028\u2028", "[x] ")]
    [InlineData(1, "", " \"&amp;\u0085\u0085", "[x] ")]
    [InlineData(1, "", " \"&amp;\f\f", "[x] ")]
    [InlineData(1, "", " \"&amp;\n\u00a0\n", "[x] ")]
    [InlineData(1, "", " \"&amp;\n\v\n", "[x] ")]
    [InlineData(1, "", " \"&amp;\n\u2003\n", "[x] ")]
    public void Given_One_Long_Reference_Used_Often_It_Ends_Small(
        int length, string mark, string title, string use)
    {
        // Arrange
        var rest = title.Length == 0 ? "" : $"{title}{new string('a', 100_000)}\"";
        var address = $"> [x]: http://a.example/{mark}{new string('a', length)}{rest}\n\n";
        var uses = string.Concat(Enumerable.Repeat(use, (ShownText.MaxLength - address.Length) / use.Length));
        var before = GC.GetAllocatedBytesForCurrentThread();

        // Act
        SafeMarkdown.Render(address + uses);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        // Assert
        allocated.Should().BeLessThan(200_000_000);
    }

    [Fact]
    public void Given_References_As_People_Write_Them_They_Are_Links()
    {
        // Arrange
        var uses = string.Concat(Enumerable.Repeat("[Preise][p] ", 1_000));

        // Act
        var html = SafeMarkdown.Render($"{uses}\n\n[p]: https://a.example/preise \"Alle\"");

        // Assert
        html.Should().Contain("<a href=\"https://a.example/preise\"");
    }

    [Theory]
    [InlineData("a|", "\n")]
    [InlineData("a|", "\r")]
    [InlineData("a|", "\r\n")]
    [InlineData("\u2028|", "\n")]
    public void Given_A_Table_That_Would_Be_Padded_To_Millions_Of_Cells_It_Is_Not_Rendered(string cell, string end)
    {
        // Arrange
        var header = string.Concat(Enumerable.Repeat(cell, 5_000));
        var line = string.Concat(Enumerable.Repeat("-|", 5_000));
        var rows = string.Concat(Enumerable.Repeat($"a|{end}", 10_000));

        // Act
        var html = SafeMarkdown.Render($"{header}{end}{line}{end}{rows}");

        // Assert
        html.Should().BeNull();
    }
}
