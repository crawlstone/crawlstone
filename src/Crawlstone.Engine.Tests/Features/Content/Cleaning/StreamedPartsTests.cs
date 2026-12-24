using AngleSharp.Dom;
using Crawlstone.Engine.Features.Content.Cleaning;
using Crawlstone.Engine.Features.Content.Dom;

namespace Crawlstone.Engine.Tests.Features.Content.Cleaning;

public class StreamedPartsTests : UnitTestBase
{
    [Theory]
    [InlineData("<!--$?--><template id=B:0></template><i>wait</i><!--/$--><p>end</p><div hidden id=S:0><b>x</b></div>",
        "<b>x</b><p>end</p>")]
    [InlineData("<template id=B:0></template><i>wait</i><div hidden id=S:0><b>x</b></div>", "<b>x</b><i>wait</i>")]
    [InlineData("<template id=B:0></template><div hidden id=S:7><b>x</b></div><script>$RC(\"B:0\",\"S:7\")</script>",
        "<b>x</b>")]
    [InlineData("<template id=B:0></template><div hidden id=S:7>x</div><template data-rci data-bid=B:0 data-sid=S:7></template>",
        "x")]
    [InlineData("<template id=a-B:a></template><div hidden id=a-S:a>x</div>", "x")]
    [InlineData("<template id=B:0></template><template id=B:0></template><div hidden id=S:0>x</div>", "x")]
    [InlineData("<div hidden id=S:0>x<template id=B:0></template></div>", "x")]
    [InlineData("<div hidden id=S:0>x<template id=B:1></template></div><div hidden id=S:1>y<template id=B:0></template></div>",
        "xy")]
    [InlineData("<table><tbody><template id=P:1></template></tbody></table><table hidden><tbody id=S:1><tr><td>x</td></tr></tbody></table>",
        "<table><tbody><tr><td>x</td></tr></tbody></table><table hidden=\"\"></table>")]
    [InlineData("<p>a</p><div hidden id=S:0>x<template id=B:1></template></div><div hidden id=S:1>y</div><template id=B:0></template>",
        "<p>a</p>xy")]
    [InlineData("<div hidden id=S:0>x<div hidden id=S:1>y</div></div><script>$RC(\"B:0\",\"S:0\");$RC(\"B:1\",\"S:1\")</script>",
        "xy")]
    [InlineData("<template id=B:1></template><p>a</p><template id=B:0></template><div hidden id=S:1>x</div>"
        + "<script>$RC(\"B:0\",\"S:1\")</script>", "<p>a</p>x")]
    [InlineData("<div hidden id=S:0>x</div>", "<div hidden=\"\" id=\"S:0\">x</div>")]
    [InlineData("<div id=S:0>x</div><template id=B:0></template>", "<div id=\"S:0\">x</div>")]
    public void Given_A_Late_Part_It_Stands_In_The_Place_That_Waits_For_It(string html, string expected)
    {
        // Arrange
        var page = HtmlDom.Parse("<body>" + html, Ct);

        // Act
        var copy = ReadingCopy.Of(page, Ct);

        // Assert
        copy.Body!.InnerHtml.Should().Be(expected);
    }

    [Fact]
    public void Given_A_Body_Named_Like_A_Part_The_Page_Is_Read()
    {
        // Arrange
        var page = HtmlDom.Parse("<body hidden id=S:0><template id=B:0></template><p>x</p>", Ct);

        // Act
        var copy = ReadingCopy.Of(page, Ct);

        // Assert
        copy.Body!.InnerHtml.Should().Be("<p>x</p>");
    }

    [Fact]
    public void Given_Deep_Parts_Inside_Each_Other_The_Copy_Is_No_Deeper_Than_A_Page()
    {
        // Arrange
        var open = string.Concat(Enumerable.Repeat("<div>", 400));
        var close = string.Concat(Enumerable.Repeat("</div>", 400));
        var parts = Enumerable
            .Range(0, 50)
            .Select(number => $"<div hidden id=S:{number:x}>{open}w<br><template id=B:{number + 1:x}></template>{close}</div>");
        var page = HtmlDom.Parse("<body><template id=B:0></template>" + string.Concat(parts), Ct);

        // Act
        var copy = ReadingCopy.Of(page, Ct);
        var levels = copy.Descendants().OfType<IText>().Max(text => text.Ancestors().Count());

        // Assert
        levels.Should().BeLessThanOrEqualTo(514);
        copy.Body!.TextContent.Should().Be(new string('w', 50));
        copy.QuerySelectorAll("br").Should().HaveCount(50);
    }
}
