using Crawlstone.Engine.Content.Documents;
using Crawlstone.Engine.Content.Documents.PowerPoint;
using Crawlstone.Engine.Tests.Content.Documents.Support;
using DocumentFormat.OpenXml.Presentation;
using static Crawlstone.Engine.Tests.Content.Documents.Support.PowerPointSources;

namespace Crawlstone.Engine.Tests.Content.Documents.PowerPoint;

public class PowerPointParserTests : UnitTestBase
{
    [Fact]
    public void Given_Slides_Each_Has_Its_Title_Its_Text_And_Its_Notes()
    {
        // Arrange
        var slides = PowerPointSources.Of(
            [
                Text(null, "Seals leak", "Valves hold"),
                Text(PlaceholderValues.Title, "Findings"),
                Text(PlaceholderValues.Footer, "Confidential"),
                Notes("Say it slowly")
            ],
            [Table(["Item", "Price"], ["Pump", "12"])]);

        // Act
        var parsed = Parse(slides);

        // Assert
        parsed.Metadata.PageCount.Should().Be(2);
        parsed.Warnings.Should().BeEmpty();
        parsed.Markdown.Should().Be(
            """
            ## Findings

            Seals leak

            Valves hold

            **Notes**

            Say it slowly

            ## Slide 2

            | Item | Price |
            | --- | --- |
            | Pump | 12 |

            """);
    }

    [Fact]
    public void Given_A_Shape_With_A_Stand_In_Its_Text_Is_There_Once()
    {
        // Act
        var parsed = Parse(PowerPointSources.Of([WithStandIn("Seals")]));

        // Assert
        parsed.Words.Count(word => word == "Seals").Should().Be(1);
    }

    [Fact]
    public void Given_A_Chart_A_Warning_Says_It_Is_Missing()
    {
        // Act
        var parsed = Parse(PowerPointSources.Of([Chart()]));

        // Assert
        parsed.Warnings.Should().Equal("Charts and diagrams were left out.");
    }

    [Fact]
    public void Given_More_Slides_Than_May_Be_Read_A_Warning_Says_How_Many_There_Are()
    {
        // Act
        var parsed = Parse(PowerPointSources.Of([Text(null, "one")], [Text(null, "two")]), maxSlides: 1);

        // Assert
        parsed.Html.Should().Contain("one");
        parsed.Html.Should().NotContain("two");
        parsed.Metadata.PageCount.Should().Be(2);
        parsed.Metadata.PagesRead.Should().Be(1);
        parsed.Warnings.Should().Equal("Only the first 1 of 2 slides were read.");
    }

    private static ParsedDocument Parse(byte[] slides, int maxSlides = 500) =>
        PowerPointParser.Parse(new MemoryStream(slides), maxSlides);
}
