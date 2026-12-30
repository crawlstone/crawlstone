using Crawlstone.Ui.Overlays.Popovers;
using Crawlstone.Ui.Primitives;
using Crawlstone.Ui.Tests.Overlays.Support;

namespace Crawlstone.Ui.Tests.Overlays.Popovers;

public class ChartTooltipTests : OverlaysTestBase
{
    [Fact]
    public void Given_Rows_It_Shows_Each_With_Its_Number_And_Tone_Under_The_Title()
    {
        // Act
        var cut = Render<ChartTooltip>(parameters => parameters
            .Add(tooltip => tooltip.Title, Overlays.Hint)
            .Add(tooltip => tooltip.Rows, [new("Succeeded", "12", Tone.Success), new("Cancelled", "3")]));

        // Assert
        cut.Find(".chart-tooltip-title").TextContent.Should().Be(Overlays.Hint);
        cut.FindAll(".chart-tooltip-label").Select(label => label.TextContent).Should().Equal("Succeeded", "Cancelled");
        cut.FindAll(".chart-tooltip-value").Select(value => value.TextContent).Should().Equal("12", "3");
        cut.FindAll(".chart-tooltip-row").Select(row => row.GetAttribute("data-tone"))
            .Should().Equal("success", "neutral");
    }

    [Fact]
    public void It_Anchors_The_Card_To_Its_Column_And_Leaves_The_Browsers_Own_Tooltip_Out()
    {
        // Act
        var cut = Render<ChartTooltip>(parameters => parameters
            .Add(tooltip => tooltip.Title, Overlays.Hint)
            .AddChildContent("<i>12</i>"));

        // Assert
        var anchor = cut.Find(".chart-tooltip").GetAttribute("style")!.Replace("anchor-name: ", "");
        cut.Find(".chart-tooltip-content").GetAttribute("style").Should().Be($"position-anchor: {anchor}");
        cut.Find(".chart-tooltip > i").TextContent.Should().Be("12");
        cut.FindAll("[title]").Should().BeEmpty();
    }
}
