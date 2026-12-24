using AngleSharp.Dom;
using Crawlstone.Engine.Features.Content;
using Crawlstone.Engine.Features.Content.Dom;
using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Tests.Features.Content.Dom;

public class HtmlDomTests : UnitTestBase
{
    [Theory]
    [InlineData("<div>")]
    [InlineData("<span>")]
    [InlineData("<ul><li>")]
    [InlineData("<blockquote>")]
    [InlineData("<table><tr><td>")]
    public void Given_Megabytes_Of_Nesting_The_Dom_Stays_Shallow_And_Keeps_The_Text(string tag)
    {
        // Arrange
        var html = string.Concat(Enumerable.Repeat(tag, 50_000)) + "needle";

        // Act
        var document = HtmlDom.Parse(html, Ct);

        // Assert
        DepthOf(document.Body!).Should().BeLessThan(512);
        document.Body!.TextContent.Should().Be("needle");
    }

    [Theory]
    [InlineData("<br>", 1)]
    [InlineData("<!---->", 1)]
    [InlineData("a<br>", 2)]
    public void Given_Too_Many_Nodes_Of_Any_Kind_It_Is_Too_Large(string unit, int nodes)
    {
        // Arrange
        var html = string.Concat(Enumerable.Repeat(unit, PageBudget.MaxNodes / nodes));

        // Act
        var thrown = Record.Exception(() => HtmlDom.Parse(html, Ct));

        // Assert
        thrown.Should().BeOfType<CrawlstoneException>();
        ((CrawlstoneException)thrown!).Error.Code.Should().Be(ErrorCode.TooLarge);
    }

    // A page of 20 KB: each paragraph opens the five hundred bold elements of the first one again
    [Fact]
    public void Given_Formatting_That_Each_Block_Opens_Again_The_Copies_Count_As_Nodes()
    {
        // Arrange
        var formatting = string.Concat(Enumerable.Range(0, 500).Select(number => $"<b id={number}>"));
        var blocks = string.Concat(Enumerable.Repeat("<p>x", 3_000));

        // Act
        var thrown = Record.Exception(() => HtmlDom.Parse("<p>" + formatting + blocks, Ct));

        // Assert
        thrown.Should().BeOfType<CrawlstoneException>();
        ((CrawlstoneException)thrown!).Error.Code.Should().Be(ErrorCode.TooLarge);
    }

    [Fact]
    public void Given_An_Element_Of_Many_Attributes_That_Is_Copied_They_Count_As_Nodes()
    {
        // Arrange
        var attributes = string.Join(' ', Enumerable.Range(0, 50_000).Select(number => "a" + number));
        var blocks = string.Concat(Enumerable.Repeat("<p>x", 200));

        // Act
        var thrown = Record.Exception(() => HtmlDom.Parse($"<p><b {attributes}>{blocks}", Ct));

        // Assert
        thrown.Should().BeOfType<CrawlstoneException>();
        ((CrawlstoneException)thrown!).Error.Code.Should().Be(ErrorCode.TooLarge);
    }

    // A page of 14 KB took 18 s and 1.8 GB (D68): the parser opens each of these again in every block
    [Fact]
    public void Given_Countless_Tags_Left_Open_The_Page_Is_Too_Large()
    {
        // Arrange
        var open = string.Concat(Enumerable.Range(0, 500).Select(number => $"<b id=b{number}>"));
        var html = "<p>" + open + string.Concat(Enumerable.Repeat("<p>w", 900));

        // Act
        var act = () => HtmlDom.Parse(html, Ct);

        // Assert
        act.Should().Throw<CrawlstoneException>().WithMessage("*leaves tags such as <b>*");
    }

    [Fact]
    public void Given_Countless_Links_That_Are_Closed_None_Counts_As_Left_Open()
    {
        // Arrange
        var html = string.Concat(Enumerable.Repeat("<p><a href=/a title=t rel=r><b>w</b></a></p>", 80_000));

        // Act
        var document = HtmlDom.Parse(html, Ct);

        // Assert
        document.QuerySelectorAll("a").Should().HaveCount(80_000);
    }

    [Fact]
    public void Given_A_Few_Tags_Left_Open_On_A_Long_Page_It_Is_Read()
    {
        // Arrange
        var html = "<p><font size=2 color=red><b><i>" + string.Concat(Enumerable.Repeat("<p>w</p>", 10_000));

        // Act
        var document = HtmlDom.Parse(html, Ct);

        // Assert
        document.QuerySelectorAll("p").Should().HaveCount(10_001);
    }

    [Fact]
    public void Given_A_Meta_Tag_For_Each_Paragraph_Of_A_Large_Page_It_Is_Too_Large()
    {
        // Arrange
        var html = string.Concat(Enumerable.Repeat("<meta><p>some words of a page</p>", 100_000));

        // Act
        var act = () => HtmlDom.Parse(html, Ct);

        // Assert
        act.Should().Throw<CrawlstoneException>().WithMessage("*too many <meta> tags*");
    }

    [Theory]
    [InlineData(100, 0)]
    [InlineData(600, 1)]
    public void Given_A_Page_Deeper_Than_The_Parser_Goes_It_Is_Read_With_A_Warning(int levels, int warnings)
    {
        // Arrange
        var budget = new PageBudget(Ct);

        // Act
        HtmlDom.Parse(string.Concat(Enumerable.Repeat("<div>", levels)) + "w", budget);

        // Assert
        budget.Warnings.Should().HaveCount(warnings);
    }

    [Fact]
    public void Given_A_Cancelled_Token_The_Parser_Stops()
    {
        // Arrange
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();

        // Act
        var parse = () => HtmlDom.Parse("<p>x</p>", cancelled.Token);

        // Assert
        parse.Should().Throw<OperationCanceledException>();
    }

    private static int DepthOf(INode root)
    {
        var deepest = 0;
        var pending = new Stack<(INode Node, int Depth)>();
        pending.Push((root, 0));

        while (pending.TryPop(out var next))
        {
            deepest = Math.Max(deepest, next.Depth);

            foreach (var child in next.Node.ChildNodes)
            {
                pending.Push((child, next.Depth + 1));
            }
        }

        return deepest;
    }
}
