using Crawlstone.Ui.DataDisplay.Panels;
using Crawlstone.Ui.Tests.DataDisplay.Support;

namespace Crawlstone.Ui.Tests.DataDisplay.Panels;

public class PanelTests : DataDisplayTestBase
{
    [Fact]
    public void Given_A_Title_It_Names_The_Section()
    {
        // Act
        var cut = Render<Panel>(parameters => parameters
            .Add(panel => panel.Title, DataDisplay.Language)
            .AddChildContent(DataDisplay.Code));

        // Assert
        cut.Find("h2").TextContent.Should().Be(DataDisplay.Language);
        cut.Find("section").GetAttribute("aria-labelledby").Should().Be(cut.Find("h2").Id);
    }

    [Fact]
    public void Given_No_Title_It_Is_A_Surface_Alone()
    {
        // Act
        var cut = Render<Panel>(parameters => parameters.AddChildContent(DataDisplay.Language));

        // Assert
        cut.FindAll("header").Should().BeEmpty();
        cut.Find("section").HasAttribute("aria-labelledby").Should().BeFalse();
    }
}
