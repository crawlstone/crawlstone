using Crawlstone.Dashboard.Components.Playground;
using Crawlstone.Tests.Components.Playground.Support;

namespace Crawlstone.Tests.Components.Playground;

public class ActionListTests : PlaygroundPageTestBase
{
    private const string TwoActions = """[{"type":"click","selector":"#a"},{"type":"press","key":"Enter"}]""";

    private IRenderedComponent<Crawlstone.Components.Playground.PlaygroundPage> RenderWithTwo() =>
        RenderPage($"?url={Uri.EscapeDataString(Playground.Address)}&actions={Uri.EscapeDataString(TwoActions)}");

    [Fact]
    public async Task Given_An_Action_Of_The_Menu_It_Is_The_Last_Step()
    {
        // Arrange
        var cut = RenderWithTwo();
        var item = cut.FindAll("[role=menuitem]").First(entry => entry.TextContent.Trim() == "Scroll");

        // Act
        await item.ClickAsync();

        // Assert
        cut.Steps().Should().Equal("1. Click", "2. Press a key", "3. Scroll");
        cut.Find(".actions [role=status]").TextContent.Should().Be("Scroll added as step 3");
    }

    [Fact]
    public async Task Given_A_Move_The_Steps_Change_Places_And_It_Is_Told()
    {
        // Arrange
        var cut = RenderWithTwo();

        // Act
        await cut.ByName("Move up: Press a key, step 2").ClickAsync();

        // Assert
        cut.Steps().Should().Equal("1. Press a key", "2. Click");
        cut.Find(".actions [role=status]").TextContent.Should().Be("Press a key is now step 1 of 2");
    }

    [Fact]
    public void The_First_Step_Moves_No_Further_Up_And_The_Last_Not_Down()
    {
        // Act
        var cut = RenderWithTwo();

        // Assert
        cut.ByName("Move up: Click, step 1").HasAttribute("disabled").Should().BeTrue();
        cut.ByName("Move down: Click, step 1").HasAttribute("disabled").Should().BeFalse();
        cut.ByName("Move down: Press a key, step 2").HasAttribute("disabled").Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_Removed_Step_The_Others_Move_Up()
    {
        // Arrange
        var cut = RenderWithTwo();

        // Act
        await cut.ByName("Remove: Click, step 1").ClickAsync();

        // Assert
        cut.Steps().Should().Equal("1. Press a key");
    }

    [Fact]
    public async Task Given_An_Empty_Step_It_Says_What_Is_Missing_And_Runs_Nothing()
    {
        // Arrange
        var cut = RenderWithTwo();
        await cut.FindAll(".actions input")[0].InputAsync("");

        // Act
        await cut.Find("form.bar").SubmitAsync();

        // Assert
        cut.Find(".actions .form-field-error").TextContent.Trim().Should().Be("Enter the selector of what to click.");
        Scraper.Asked.Should().BeEmpty();
    }
}
