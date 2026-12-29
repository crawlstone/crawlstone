using AngleSharp.Dom;
using Crawlstone.Engine.Content.Dom;
using Crawlstone.Engine.Content.Metadata;
using Crawlstone.Engine.Content.Options;
using Crawlstone.Engine.Content.Pipeline;
using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Tests.Content.Metadata;

public class AttributeReaderTests : UnitTestBase
{
    private readonly PageBudget _budget = new(Ct);

    [Fact]
    public void Given_More_Values_Than_Are_Listed_A_Warning_Says_So()
    {
        // Arrange
        var items = string.Concat(Enumerable.Repeat("<i id=a></i>", AttributeReader.MaxValues + 1));

        // Act
        var attributes = AttributeReader.Read(Parse(items), [Ids("i"), Ids("body, i")], _budget);

        // Assert
        attributes[0].Values.Should().HaveCount(AttributeReader.MaxValues);
        attributes[1].Values.Should().BeEmpty();
        _budget.Warnings.Should().ContainSingle();
    }

    [Fact]
    public void Given_Longer_Values_Than_One_Part_May_Be_The_Rest_Is_Left_Out_With_A_Warning()
    {
        // Arrange
        var page = $"<i id='{new string('a', PageBudget.MaxWritten / 2 + 1)}'></i>";

        // Act
        var attributes = AttributeReader.Read(Parse(page), [Ids("i"), Ids("i")], _budget);

        // Assert
        attributes[0].Values.Should().ContainSingle();
        attributes[1].Values.Should().BeEmpty();
        _budget.Warnings.Should().ContainSingle();
    }

    // One alone costs two thirds of the limit
    [Theory]
    [InlineData(1, false)]
    [InlineData(2, true)]
    public void Given_Costly_Selectors_They_Share_One_Limit(int count, bool isTooMuch)
    {
        // Arrange
        var page = Parse(string.Concat(Enumerable.Repeat("<p id=a>w</p>", 11_500)));
        var selectors = Enumerable.Repeat(Ids("p:nth-of-type(2)"), count).ToList();

        // Act
        var thrown = Record.Exception(() => AttributeReader.Read(page, selectors, _budget));

        // Assert
        (thrown is CrawlstoneException { Error.Code: ErrorCode.TooLarge }).Should().Be(isTooMuch);
    }

    private static IDocument Parse(string html) => HtmlDom.Parse(html, Ct);

    private static AttributeSelector Ids(string selector) =>
        new()
        {
            Selector = selector,
            Attribute = "id"
        };
}
