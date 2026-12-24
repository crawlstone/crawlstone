using Crawlstone.Ui.DataDisplay.EmptyStates;
using Crawlstone.Ui.Foundations.Buttons;
using Crawlstone.Ui.Foundations.Icons;
using Crawlstone.Ui.Tests.DataDisplay.Support;

namespace Crawlstone.Ui.Tests.DataDisplay.EmptyStates;

public class EmptyStateTests : DataDisplayTestBase
{
    [Fact]
    public void Shows_Its_One_Sentence_Without_An_Icon_Or_An_Action()
    {
        // Act
        var cut = Render<EmptyState>(parameters => parameters.Add(empty => empty.Text, DataDisplay.EmptyText));

        // Assert
        cut.Find(".empty-state-text").TextContent.Should().Be(DataDisplay.EmptyText);
        cut.FindAll(".empty-state-icon").Should().BeEmpty();
        cut.FindAll(".empty-state-action").Should().BeEmpty();
    }

    [Fact]
    public void Given_An_Icon_It_Shows_It_Above_The_Sentence_Hidden_From_Screen_Readers()
    {
        // Act
        var cut = Render<EmptyState>(parameters => parameters
            .Add(empty => empty.Text, DataDisplay.EmptyText)
            .Add(empty => empty.Icon, IconName.Inbox));

        // Assert
        cut.Find(".empty-state-icon svg").GetAttribute("data-icon").Should().Be("inbox");
        cut.Find(".empty-state-icon svg").GetAttribute("aria-hidden").Should().Be("true");
    }

    [Fact]
    public void Given_An_Action_It_Shows_It_Below_The_Sentence()
    {
        // Act
        var cut = Render<EmptyState>(parameters => parameters
            .Add(empty => empty.Text, DataDisplay.EmptyText)
            .Add<Button>(empty => empty.Action, button => button.AddChildContent(DataDisplay.ActionLabel)));

        // Assert
        cut.Find(".empty-state-action button").TextContent.Trim().Should().Be(DataDisplay.ActionLabel);
    }

    [Fact]
    public void Given_A_Class_And_Attributes_They_Land_On_The_Root()
    {
        // Act
        var cut = Render<EmptyState>(parameters => parameters
            .Add(empty => empty.Text, DataDisplay.EmptyText)
            .Add(empty => empty.Class, "jobs-empty")
            .AddUnmatched("data-testid", "empty"));

        // Assert
        cut.Find(".empty-state").ClassList.Should().Equal("empty-state", "jobs-empty");
        cut.Find(".empty-state").GetAttribute("data-testid").Should().Be("empty");
    }
}
