using Bunit.Rendering;
using Crawlstone.Ui.Overlays.Dialogs;
using Crawlstone.Ui.Overlays.Toasts;
using Crawlstone.Ui.Tests.Overlays.Support;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace Crawlstone.Ui.Tests.Overlays.Dialogs;

public class DialogTests : OverlaysTestBase
{
    [Fact]
    public void Given_Closed_It_Renders_An_Empty_Dialog_It_Does_Not_Open()
    {
        // Act
        var cut = Render<Dialog>(parameters => parameters.Add(dialog => dialog.Title, Overlays.Dialog.Title));

        // Assert
        cut.Find("dialog").GetAttribute("data-state").Should().Be("closed");
        cut.Find("dialog").ChildElementCount.Should().Be(0);

        Overlay.VerifyNotInvoke("showModal");
    }

    [Fact]
    public void Given_Open_It_Opens_The_Dialog_Modally()
    {
        // Act
        var cut = Render<Dialog>(parameters => parameters
            .Add(dialog => dialog.Title, Overlays.Dialog.Title)
            .Add(dialog => dialog.Open, true));

        // Assert
        cut.Find("dialog").GetAttribute("data-state").Should().Be("open");

        Overlay.VerifyInvoke("showModal").Assert.Targets(cut.Find("dialog").ReferenceId);
    }

    [Fact]
    public void Given_Open_It_Is_Named_By_Its_Title_And_Described_By_Its_Description()
    {
        // Act
        var cut = Render<Dialog>(parameters => parameters
            .Add(dialog => dialog.Title, Overlays.Dialog.Title)
            .Add(dialog => dialog.Description, Overlays.Dialog.Description)
            .Add(dialog => dialog.Open, true));

        // Assert
        cut.Find("h2").TextContent.Should().Be(Overlays.Dialog.Title);
        cut.Find("dialog").GetAttribute("aria-labelledby").Should().Be(cut.Find("h2").Id);

        cut.Find("p").TextContent.Should().Be(Overlays.Dialog.Description);
        cut.Find("dialog").GetAttribute("aria-describedby").Should().Be(cut.Find("p").Id);
    }

    [Fact]
    public void Given_No_Description_It_Is_Described_By_Nothing()
    {
        // Act
        var cut = Render<Dialog>(parameters => parameters
            .Add(dialog => dialog.Title, Overlays.Dialog.Title)
            .Add(dialog => dialog.Open, true));

        // Assert
        cut.FindAll("p").Should().BeEmpty();
        cut.Find("dialog").HasAttribute("aria-describedby").Should().BeFalse();
    }

    [Fact]
    public void Given_Long_Content_It_Scrolls_In_The_Body_Between_The_Header_And_The_Footer()
    {
        // Act
        var cut = Render<Dialog>(parameters => parameters
            .Add(dialog => dialog.Title, Overlays.Dialog.Title)
            .Add(dialog => dialog.Open, true)
            .AddChildContent(string.Concat(Enumerable.Repeat($"<p>{Overlays.Paragraph}</p>", 40)))
            .Add(dialog => dialog.Footer, $"<button>{Overlays.TriggerLabel}</button>"));

        // Assert
        cut.FindAll(".dialog-body p").Should().HaveCount(40);
        cut
            .Find(".dialog-header + .dialog-body + .dialog-footer button")
            .TextContent
            .Should()
            .Be(Overlays.TriggerLabel);
    }

    [Fact]
    public void Given_Open_Its_Close_Button_Closes_The_Dialog_In_The_Browser()
    {
        // Act
        var cut = Render<Dialog>(parameters => parameters
            .Add(dialog => dialog.Title, Overlays.Dialog.Title)
            .Add(dialog => dialog.Open, true));

        // Assert
        cut.Find("button.dialog-close").GetAttribute("aria-label").Should().Be("Close");
        cut.Find("button.dialog-close").GetAttribute("command").Should().Be("close");
        cut.Find("button.dialog-close").GetAttribute("commandfor").Should().Be(cut.Find("dialog").Id);
    }

    [Fact]
    public void Given_Not_Dismissible_Its_Close_Button_Is_Disabled_And_Its_Markup_Holds_Escape()
    {
        // Act
        var cut = Render<Dialog>(parameters => parameters
            .Add(dialog => dialog.Title, Overlays.Dialog.Title)
            .Add(dialog => dialog.Open, true)
            .Add(dialog => dialog.Dismissible, false));

        // Assert
        cut.Find("button.dialog-close").HasAttribute("disabled").Should().BeTrue();
        cut.Find("dialog").GetAttribute("data-dismissible").Should().Be("false");
    }

    [Fact]
    public void Given_Dismissible_By_Default_Its_Close_Button_Is_Enabled_And_Its_Markup_Leaves_Escape_Alone()
    {
        // Act
        var cut = Render<Dialog>(parameters => parameters
            .Add(dialog => dialog.Title, Overlays.Dialog.Title)
            .Add(dialog => dialog.Open, true));

        // Assert
        cut.Find("button.dialog-close").HasAttribute("disabled").Should().BeFalse();
        cut.Find("dialog").HasAttribute("data-dismissible").Should().BeFalse();
        cut.Find("dialog").HasAttribute("data-outside").Should().BeFalse();
    }

    [Fact]
    public void Given_Not_Closing_Outside_Its_Markup_Holds_The_Click_And_Its_Close_Button_Stays_Enabled()
    {
        // Act
        var cut = Render<Dialog>(parameters => parameters
            .Add(dialog => dialog.Title, Overlays.Dialog.Title)
            .Add(dialog => dialog.Open, true)
            .Add(dialog => dialog.ClosesOutside, false));

        // Assert
        cut.Find("dialog").GetAttribute("data-outside").Should().Be("keep");
        cut.Find("button.dialog-close").HasAttribute("disabled").Should().BeFalse();
    }

    [Fact]
    public void Given_OnDismiss_Its_Markup_Holds_Escape_For_The_Page_And_Its_Close_Button_Closes_Nothing()
    {
        // Act
        var cut = Render<Dialog>(parameters => parameters
            .Add(dialog => dialog.Title, Overlays.Dialog.Title)
            .Add(dialog => dialog.Open, true)
            .Add(dialog => dialog.OnDismiss, () => { }));

        // Assert
        cut.Find("dialog").GetAttribute("data-dismissible").Should().Be("ask");
        cut.Find("button.dialog-close").HasAttribute("command").Should().BeFalse();
        cut.Find("button.dialog-close").HasAttribute("commandfor").Should().BeFalse();
    }

    [Fact]
    public async Task Given_OnDismiss_Escape_Raises_It_And_Leaves_The_Dialog_Open()
    {
        // Arrange
        var dismissed = 0;
        var cut = Render<Dialog>(parameters => parameters
            .Add(dialog => dialog.Title, Overlays.Dialog.Title)
            .Add(dialog => dialog.Open, true)
            .Add(dialog => dialog.OnDismiss, () => dismissed++));

        // Act
        await cut.Find("dialog").TriggerEventAsync("oncancel", EventArgs.Empty);

        // Assert
        dismissed.Should().Be(1);
        cut.Instance.Open.Should().BeTrue();
    }

    [Fact]
    public async Task Given_OnDismiss_The_Close_Button_Raises_It()
    {
        // Arrange
        var dismissed = 0;
        var cut = Render<Dialog>(parameters => parameters
            .Add(dialog => dialog.Title, Overlays.Dialog.Title)
            .Add(dialog => dialog.Open, true)
            .Add(dialog => dialog.OnDismiss, () => dismissed++));

        // Act
        await cut.Find("button.dialog-close").ClickAsync(new MouseEventArgs());

        // Assert
        dismissed.Should().Be(1);
        cut.Instance.Open.Should().BeTrue();
    }

    [Fact]
    public async Task Given_OnDismiss_But_Not_Dismissible_Escape_Raises_Nothing()
    {
        // Arrange
        var dismissed = 0;
        var cut = Render<Dialog>(parameters => parameters
            .Add(dialog => dialog.Title, Overlays.Dialog.Title)
            .Add(dialog => dialog.Open, true)
            .Add(dialog => dialog.Dismissible, false)
            .Add(dialog => dialog.OnDismiss, () => dismissed++));

        // Act
        await cut.Find("dialog").TriggerEventAsync("oncancel", EventArgs.Empty);

        // Assert
        dismissed.Should().Be(0);
        cut.Find("dialog").GetAttribute("data-dismissible").Should().Be("false");
    }

    [Fact]
    public async Task Given_Escape_Or_The_Close_Button_It_Raises_OpenChanged_And_Drops_The_Content()
    {
        // Arrange
        var changes = new List<bool>();
        var cut = Render<Dialog>(parameters => parameters
            .Add(dialog => dialog.Title, Overlays.Dialog.Title)
            .Add(dialog => dialog.Open, true)
            .Add(dialog => dialog.OpenChanged, open => changes.Add(open)));

        // Act
        await cut.Find("dialog").TriggerEventAsync("onclose", EventArgs.Empty);

        // Assert
        changes.Should().Equal(false);
        cut.Instance.Open.Should().BeFalse();
        cut.Find("dialog").ChildElementCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_Open_Turned_False_It_Closes_The_Dialog_Without_Raising_OpenChanged()
    {
        // Arrange
        var changes = new List<bool>();
        var cut = Render<Dialog>(parameters => parameters
            .Add(dialog => dialog.Title, Overlays.Dialog.Title)
            .Add(dialog => dialog.Open, true)
            .Add(dialog => dialog.OpenChanged, open => changes.Add(open)));

        var dialog = cut.Find("dialog").ReferenceId;

        // Act
        cut.Render(parameters => parameters.Add(dialog => dialog.Open, false));
        await cut.Find("dialog").TriggerEventAsync("onclose", EventArgs.Empty);

        // Assert
        Overlay.VerifyInvoke("close").Assert.Targets(dialog);
        cut.Find("dialog").ChildElementCount.Should().Be(0);

        changes.Should().BeEmpty();
    }

    [Fact]
    public void Given_Open_It_Raises_OnOpened_Once_The_Dialog_Shows()
    {
        // Arrange
        var opened = 0;

        // Act
        Render<Dialog>(parameters => parameters
            .Add(dialog => dialog.Title, Overlays.Dialog.Title)
            .Add(dialog => dialog.Open, true)
            .Add(dialog => dialog.OnOpened, () => opened++));

        // Assert
        opened.Should().Be(1);
    }

    [Fact]
    public async Task Given_Open_Turned_False_It_Raises_OnClosed_Once_The_Browser_Closed_The_Dialog()
    {
        // Arrange
        var closed = 0;
        var cut = Render<Dialog>(parameters => parameters
            .Add(dialog => dialog.Title, Overlays.Dialog.Title)
            .Add(dialog => dialog.Open, true)
            .Add(dialog => dialog.OnClosed, () => closed++));

        cut.Render(parameters => parameters.Add(dialog => dialog.Open, false));
        var closedBefore = closed;

        // Act
        await cut.Find("dialog").TriggerEventAsync("onclose", EventArgs.Empty);

        // Assert
        closedBefore.Should().Be(0);
        closed.Should().Be(1);
    }

    [Fact]
    public void Given_A_Failing_Script_The_Render_Goes_On_Without_An_Error()
    {
        // Arrange
        Overlay.SetupVoid("showModal", _ => true).SetException(new JSException(Overlays.Paragraph));

        // Act
        var cut = Render<Dialog>(parameters => parameters
            .Add(dialog => dialog.Title, Overlays.Dialog.Title)
            .Add(dialog => dialog.Open, true));

        // Assert
        cut.Find("h2").TextContent.Should().Be(Overlays.Dialog.Title);
    }

    [Theory]
    [InlineData(DialogSize.Small, "small")]
    [InlineData(DialogSize.Default, "default")]
    [InlineData(DialogSize.Large, "large")]
    public void Given_A_Size_It_Sets_The_Size_Attribute(DialogSize size, string expected)
    {
        // Act
        var cut = Render<Dialog>(parameters => parameters
            .Add(dialog => dialog.Title, Overlays.Dialog.Title)
            .Add(dialog => dialog.Size, size));

        // Assert
        cut.Find("dialog").GetAttribute("data-size").Should().Be(expected);
    }

    [Fact]
    public void Given_A_Class_And_Attributes_They_Land_On_The_Dialog()
    {
        // Act
        var cut = Render<Dialog>(parameters => parameters
            .Add(dialog => dialog.Title, Overlays.Dialog.Title)
            .Add(dialog => dialog.Class, Overlays.CssClass)
            .AddUnmatched("data-testid", Overlays.CssClass));

        // Assert
        cut.Find("dialog").ClassList.Should().Equal("dialog", Overlays.CssClass);
        cut.Find("dialog").GetAttribute("data-testid").Should().Be(Overlays.CssClass);
    }

    [Fact]
    public async Task Given_A_Page_Region_The_Open_Dialog_Shows_The_Toasts_In_A_Region_Of_Its_Own()
    {
        // Arrange
        var cut = RenderPageRegionAndOpenDialog();

        // Act
        await cut.InvokeAsync(() => Toasts.Show(Overlays.ToastTitle.Default));

        // Assert
        cut.FindAll("dialog .toast-region").Should().ContainSingle();
        cut.FindAll(".toast").Should().ContainSingle();
        cut.Find("dialog .toast-title").TextContent.Should().Be(Overlays.ToastTitle.Default);
    }

    [Fact]
    public async Task Given_The_Dialog_Closed_The_Page_Region_Shows_The_Toasts_Again()
    {
        // Arrange
        var cut = RenderPageRegionAndOpenDialog();
        await cut.InvokeAsync(() => Toasts.Show(Overlays.ToastTitle.Default));

        // Act
        await cut.Find("dialog").TriggerEventAsync("onclose", EventArgs.Empty);

        // Assert
        cut.FindAll("dialog .toast-region").Should().BeEmpty();
        cut.FindAll(".toast").Should().ContainSingle();
    }

    [Fact]
    public void Given_No_Page_Region_The_Open_Dialog_Hosts_No_Region_Either()
    {
        // Act
        var cut = Render<Dialog>(parameters => parameters
            .Add(dialog => dialog.Title, Overlays.Dialog.Title)
            .Add(dialog => dialog.Open, true));

        // Assert
        cut.FindAll(".toast-region").Should().BeEmpty();
    }

    // The page's region, as an app's layout places it, and an open dialog after it
    private IRenderedComponent<ContainerFragment> RenderPageRegionAndOpenDialog() =>
        Render(builder =>
        {
            builder.OpenComponent<ToastRegion>(0);
            builder.CloseComponent();
            builder.OpenComponent<Dialog>(1);
            builder.AddComponentParameter(2, nameof(Dialog.Title), Overlays.Dialog.Title);
            builder.AddComponentParameter(3, nameof(Dialog.Open), true);
            builder.CloseComponent();
        });
}
