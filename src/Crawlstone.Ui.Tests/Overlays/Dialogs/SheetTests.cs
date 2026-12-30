using Crawlstone.Ui.Overlays.Dialogs;
using Crawlstone.Ui.Tests.Overlays.Support;

namespace Crawlstone.Ui.Tests.Overlays.Dialogs;

public class SheetTests : OverlaysTestBase
{
    [Fact]
    public void Renders_A_Closed_Dialog_Element_On_The_Right_At_The_Default_Width()
    {
        // Act
        var cut = Render<Sheet>(parameters => parameters.Add(sheet => sheet.Title, Overlays.Dialog.Title));

        // Assert
        cut.Find("dialog.sheet").GetAttribute("data-side").Should().Be("right");
        cut.Find("dialog.sheet").GetAttribute("data-size").Should().Be("default");
        cut.Find("dialog.sheet").GetAttribute("data-state").Should().Be("closed");
        cut.Find("dialog.sheet").ChildElementCount.Should().Be(0);

        Overlay.VerifyNotInvoke("showModal");
    }

    [Fact]
    public void Given_Open_It_Opens_Modally_Named_By_Its_Title_And_Described_By_Its_Description()
    {
        // Act
        var cut = Render<Sheet>(parameters => parameters
            .Add(sheet => sheet.Title, Overlays.Dialog.Title)
            .Add(sheet => sheet.Description, Overlays.Dialog.Description)
            .Add(sheet => sheet.Open, true));

        // Assert
        Overlay.VerifyInvoke("showModal").Assert.Targets(cut.Find("dialog").ReferenceId);

        cut.Find("h2").TextContent.Should().Be(Overlays.Dialog.Title);
        cut.Find("dialog").GetAttribute("aria-labelledby").Should().Be(cut.Find("h2").Id);
        cut.Find("dialog").GetAttribute("aria-describedby").Should().Be(cut.Find("p").Id);
        cut.Find("dialog").GetAttribute("closedby").Should().Be("any");
    }

    [Fact]
    public void Given_No_Description_It_Is_Described_By_Nothing()
    {
        // Act
        var cut = Render<Sheet>(parameters => parameters
            .Add(sheet => sheet.Title, Overlays.Dialog.Title)
            .Add(sheet => sheet.Open, true));

        // Assert
        cut.FindAll("p").Should().BeEmpty();
        cut.Find("dialog").HasAttribute("aria-describedby").Should().BeFalse();
    }

    [Fact]
    public void Given_Long_Content_It_Scrolls_In_The_Body_Above_The_Footer()
    {
        // Act
        var cut = Render<Sheet>(parameters => parameters
            .Add(sheet => sheet.Title, Overlays.Dialog.Title)
            .Add(sheet => sheet.Open, true)
            .AddChildContent(string.Concat(Enumerable.Repeat($"<p>{Overlays.Paragraph}</p>", 40)))
            .Add(sheet => sheet.Footer, $"<button>{Overlays.TriggerLabel}</button>"));

        // Assert
        cut.FindAll(".sheet-body p").Should().HaveCount(40);
        cut.Find(".sheet-header + .sheet-body + .sheet-footer button").TextContent.Should().Be(Overlays.TriggerLabel);
    }

    [Fact]
    public void Given_Open_Its_Close_Button_Closes_The_Sheet_In_The_Browser()
    {
        // Act
        var cut = Render<Sheet>(parameters => parameters
            .Add(sheet => sheet.Title, Overlays.Dialog.Title)
            .Add(sheet => sheet.Open, true));

        // Assert
        cut.Find("button.sheet-close").GetAttribute("aria-label").Should().Be("Close");
        cut.Find("button.sheet-close").GetAttribute("command").Should().Be("close");
        cut.Find("button.sheet-close").GetAttribute("commandfor").Should().Be(cut.Find("dialog").Id);
    }

    [Fact]
    public async Task Given_Escape_Or_The_Close_Button_It_Raises_OpenChanged_And_Drops_The_Content()
    {
        // Arrange
        var changes = new List<bool>();
        var cut = Render<Sheet>(parameters => parameters
            .Add(sheet => sheet.Title, Overlays.Dialog.Title)
            .Add(sheet => sheet.Open, true)
            .Add(sheet => sheet.OpenChanged, open => changes.Add(open)));

        // Act
        await cut.Find("dialog").TriggerEventAsync("onclose", EventArgs.Empty);

        // Assert
        changes.Should().Equal(false);
        cut.Find("dialog").ChildElementCount.Should().Be(0);
    }

    [Fact]
    public void Given_Open_Turned_False_It_Closes_The_Sheet_Without_Raising_OpenChanged()
    {
        // Arrange
        var changes = new List<bool>();
        var cut = Render<Sheet>(parameters => parameters
            .Add(sheet => sheet.Title, Overlays.Dialog.Title)
            .Add(sheet => sheet.Open, true)
            .Add(sheet => sheet.OpenChanged, open => changes.Add(open)));

        var sheet = cut.Find("dialog").ReferenceId;

        // Act
        cut.Render(parameters => parameters.Add(sheet => sheet.Open, false));

        // Assert
        Overlay.VerifyInvoke("close").Assert.Targets(sheet);

        changes.Should().BeEmpty();
    }

    [Theory]
    [InlineData(SheetSide.Right, "right")]
    [InlineData(SheetSide.Left, "left")]
    public void Given_A_Side_It_Sets_The_Side_Attribute(SheetSide side, string expected)
    {
        // Act
        var cut = Render<Sheet>(parameters => parameters
            .Add(sheet => sheet.Title, Overlays.Dialog.Title)
            .Add(sheet => sheet.Side, side));

        // Assert
        cut.Find("dialog").GetAttribute("data-side").Should().Be(expected);
    }

    [Theory]
    [InlineData(SheetSize.Default, "default")]
    [InlineData(SheetSize.Large, "large")]
    public void Given_A_Size_It_Sets_The_Size_Attribute(SheetSize size, string expected)
    {
        // Act
        var cut = Render<Sheet>(parameters => parameters
            .Add(sheet => sheet.Title, Overlays.Dialog.Title)
            .Add(sheet => sheet.Size, size));

        // Assert
        cut.Find("dialog").GetAttribute("data-size").Should().Be(expected);
    }

    [Fact]
    public void Given_Open_It_Raises_OnOpened_Once_The_Sheet_Shows()
    {
        // Arrange
        var opened = 0;

        // Act
        Render<Sheet>(parameters => parameters
            .Add(sheet => sheet.Title, Overlays.Dialog.Title)
            .Add(sheet => sheet.Open, true)
            .Add(sheet => sheet.OnOpened, () => opened++));

        // Assert
        opened.Should().Be(1);
    }
}
