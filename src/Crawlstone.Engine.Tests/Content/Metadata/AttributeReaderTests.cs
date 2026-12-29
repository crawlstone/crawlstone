using AngleSharp.Dom;
using Crawlstone.Engine.Content.Dom;
using Crawlstone.Engine.Content.Metadata;
using Crawlstone.Engine.Content.Options;
using Crawlstone.Engine.Content.Pipeline;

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

    private static IDocument Parse(string html) => HtmlDom.Parse(html, Ct);

    private static AttributeSelector Ids(string selector) =>
        new()
        {
            Selector = selector,
            Attribute = "id"
        };
}
