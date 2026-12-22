using Flint.Features.Content.Dom;
using Flint.Features.Content.MainContent;

namespace Flint.Tests.Features.Content.MainContent;

public class MainContentExtractorTests : UnitTestBase
{
    private static readonly string Prose = string.Concat(
        Enumerable.Repeat("The pump lifts water from the well, and it does so quietly. ", 12));

    [Fact]
    public void Given_A_Marked_Main_Element_Menus_And_Footers_Are_Left_Out()
    {
        // Arrange
        var html = $"<nav><a href=/>Home</a></nav><main><p>{Prose}</p><div class=share-bar>Share</div></main>"
            + "<footer>Imprint</footer>";

        // Act
        var content = Extracted(html);

        // Assert
        content.Should().Contain("lifts water");
        content.Should().NotContain("Home");
        content.Should().NotContain("Share");
        content.Should().NotContain("Imprint");
    }

    [Fact]
    public void Given_A_Main_Element_With_A_Fraction_Of_The_Text_The_Content_Beside_It_Is_Kept()
    {
        // Arrange
        var html = $"<main><p>Short teaser.</p></main><div class=post><p>{Prose}</p><p>{Prose}</p></div>";

        // Act
        var content = Extracted(html);

        // Assert
        content.Should().Contain("lifts water");
    }

    [Fact]
    public void Given_Content_Inside_Boilerplate_Names_It_Is_Not_Lost()
    {
        // Arrange
        var html = $"<div class=has-sidebar><div class=related><p>{Prose}</p></div></div>";

        // Act
        var content = Extracted(html);

        // Assert
        content.Should().Contain("lifts water");
    }

    [Fact]
    public void Given_Only_Menus_Besides_A_Few_Words_The_Cleaned_Body_Is_Taken()
    {
        // Arrange
        var html = $"<nav><a href=/a>{Prose}</a></nav><nav><a href=/b>{Prose}</a></nav><p>404</p>";

        // Act
        var content = Extracted(html);

        // Assert
        content.Should().Contain("lifts water");
        content.Should().Contain("404");
    }

    [Fact]
    public void Given_A_Whole_Body_Taken_The_Content_Holds_No_Body_Of_Its_Own()
    {
        // Act
        var content = Extracted("<nav><a href=/>Home</a></nav><div><p>A short page.</p></div>");

        // Assert
        content.Should().Be("<div><p>A short page.</p></div>");
    }

    [Fact]
    public void Given_The_Heading_Outside_The_Content_It_Goes_In_Front()
    {
        // Arrange
        var html = $"<header><h1>Well pumps</h1></header><main><p>{Prose}</p></main>";

        // Act
        var content = Extracted(html, "Well pumps | Example");

        // Assert
        content.Should().StartWith("<h1>Well pumps</h1>");
    }

    [Fact]
    public void Given_The_Heading_Inside_Another_Of_The_Content_It_Still_Goes_In_Front()
    {
        // Arrange
        var html = $"<header><h1>Pumps</h1></header><main><h2>Basic pumps</h2><p>{Prose}</p></main>";

        // Act
        var content = Extracted(html, "Pumps - Example");

        // Assert
        content.Should().StartWith("<h1>Pumps</h1>");
    }

    [Fact]
    public void Given_A_Menu_Longer_Than_The_Article_Beside_It_The_Menu_Is_Left_Out()
    {
        // Arrange
        var links = string.Concat(Enumerable.Repeat("<li><a href=/part>Another part of the manual</a></li>", 100));
        var html = $"<aside><ul>{links}</ul></aside><main><p>{Prose}</p><p>{Prose}</p></main>";

        // Act
        var content = Extracted(html);

        // Assert
        content.Should().Contain("lifts water");
        content.Should().NotContain("Another part");
    }

    private string Extracted(string html, string? title = null)
    {
        var document = HtmlDom.Parse(html, Ct);
        MainContentExtractor.Extract(document, title, Ct);

        return document.Body!.InnerHtml;
    }
}
