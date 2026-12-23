using Crawlstone.Components.Ui.Overlays;
using Crawlstone.Components.Ui.Primitives;
using Crawlstone.Tests.Components.Ui.Overlays.Support;
using Microsoft.AspNetCore.Components.Web;

namespace Crawlstone.Tests.Components.Ui.Overlays;

public class ToastRegionTests : OverlaysTestBase
{
    [Fact]
    public void Renders_A_Region_Named_Notifications_Around_A_Polite_Live_List()
    {
        // Act
        var cut = Render<ToastRegion>();

        // Assert
        cut.Find(".toast-region").GetAttribute("role").Should().Be("region");
        cut.Find(".toast-region").GetAttribute("aria-label").Should().Be("Notifications");

        cut.Find(".toast-region > ol").GetAttribute("aria-live").Should().Be("polite");
        cut.Find(".toast-region > ol").GetAttribute("aria-relevant").Should().Be("additions text");
        cut.Find(".toast-region > ol").GetAttribute("aria-atomic").Should().Be("false");
        cut.Find(".toast-region > ol").ChildElementCount.Should().Be(0);
    }

    [Fact]
    public void Shows_Itself_In_The_Top_Layer_From_The_First_Render_On()
    {
        // Act
        var cut = Render<ToastRegion>();

        // Assert
        cut.Find(".toast-region").GetAttribute("popover").Should().Be("manual");
        Overlay.VerifyInvoke("showPopover").Assert.Targets(cut.Find(".toast-region").ReferenceId);
    }

    [Fact]
    public async Task Given_A_Toast_It_Shows_Its_Title_Description_Tone_And_Action()
    {
        // Arrange
        var cut = Render<ToastRegion>();
        var action = new ToastAction(Overlays.ToastActionText, () => Task.CompletedTask);

        // Act
        await cut.InvokeAsync(() =>
            Toasts.Show(Overlays.ToastTitle.Default, Overlays.ToastDescription, Tone.Success, action));

        // Assert
        cut.Find("li .toast-title").TextContent.Should().Be(Overlays.ToastTitle.Default);
        cut.Find("li .toast-description").TextContent.Should().Be(Overlays.ToastDescription);
        cut.Find("li .toast").GetAttribute("data-tone").Should().Be("success");
        cut.Find("li .toast-action").TextContent.Trim().Should().Be(Overlays.ToastActionText);
    }

    [Fact]
    public async Task Given_A_First_Toast_It_Shows_Itself_Again_Above_Whatever_Opened_Since()
    {
        // Arrange
        var cut = Render<ToastRegion>();
        var region = cut.Find(".toast-region").ReferenceId;

        // Act
        await cut.InvokeAsync(() => Toasts.Show(Overlays.ToastTitle.Default));

        // Assert
        Overlay.VerifyInvoke("hidePopover").Assert.Targets(region);
        Overlay.VerifyInvoke("showPopover", calledTimes: 2)[1].Assert.Targets(region);
    }

    [Fact]
    public async Task Given_A_Toast_Beside_Others_It_Stays_Where_It_Is()
    {
        // Arrange
        var cut = Render<ToastRegion>();
        await cut.InvokeAsync(() => Toasts.Show(Overlays.ToastTitle.Default));

        // Act
        await cut.InvokeAsync(() => Toasts.Show(Overlays.ToastDescription));

        // Assert
        Overlay.VerifyInvoke("hidePopover", calledTimes: 1);
        Overlay.VerifyInvoke("showPopover", calledTimes: 2);
    }

    [Fact]
    public async Task Given_Four_Toasts_It_Shows_The_Newest_Three_The_Newest_Last()
    {
        // Arrange
        var cut = Render<ToastRegion>();
        string[] titles = [.. Enumerable.Range(1, 4).Select(number => $"{Overlays.ToastTitle.Default} {number}")];

        // Act
        await cut.InvokeAsync(() => Array.ForEach(titles, title => Toasts.Show(title)));

        // Assert
        cut.FindAll("li .toast-title").Select(title => title.TextContent).Should().Equal(titles[1..]);
    }

    [Fact]
    public async Task Given_Its_Time_Is_Up_A_Toast_Leaves()
    {
        // Arrange
        var cut = Render<ToastRegion>();
        await cut.InvokeAsync(() => Toasts.Show(Overlays.ToastTitle.Default));

        // Act
        await cut.InvokeAsync(() => Time.Advance(Overlays.ToastLifetime));

        // Assert
        cut.FindAll("li").Should().BeEmpty();
    }

    [Fact]
    public async Task Given_Its_Time_Is_Not_Up_A_Toast_Stays()
    {
        // Arrange
        var cut = Render<ToastRegion>();
        await cut.InvokeAsync(() => Toasts.Show(Overlays.ToastTitle.Default));

        // Act
        await cut.InvokeAsync(() => Time.Advance(Overlays.ToastLifetime - TimeSpan.FromMilliseconds(1)));

        // Assert
        cut.FindAll("li").Should().ContainSingle();
    }

    [Fact]
    public async Task Given_The_Pointer_On_It_The_Toasts_Stay_Past_Their_Time()
    {
        // Arrange
        var cut = Render<ToastRegion>();
        await cut.InvokeAsync(() => Toasts.Show(Overlays.ToastTitle.Default));

        // Act
        await cut.Find(".toast-region").PointerEnterAsync(new PointerEventArgs());
        await cut.InvokeAsync(() => Time.Advance(Overlays.ToastLifetime * 2));

        // Assert
        cut.FindAll("li").Should().ContainSingle();
        cut.Find(".toast-region").GetAttribute("data-paused").Should().Be("true");
    }

    [Fact]
    public async Task Given_The_Pointer_Left_A_Toast_Leaves_Once_The_Time_It_Had_Left_Is_Up()
    {
        // Arrange
        var cut = Render<ToastRegion>();
        await cut.InvokeAsync(() => Toasts.Show(Overlays.ToastTitle.Default));
        await cut.InvokeAsync(() => Time.Advance(Overlays.ToastLifetime / 2));
        await cut.Find(".toast-region").PointerEnterAsync(new PointerEventArgs());
        await cut.InvokeAsync(() => Time.Advance(Overlays.ToastLifetime));

        // Act
        await cut.Find(".toast-region").PointerLeaveAsync(new PointerEventArgs());
        await cut.InvokeAsync(() => Time.Advance(Overlays.ToastLifetime / 2));

        // Assert
        cut.FindAll("li").Should().BeEmpty();
        cut.Find(".toast-region").HasAttribute("data-paused").Should().BeFalse();
    }

    [Fact]
    public async Task Given_Focus_In_It_The_Toasts_Stay_Past_Their_Time()
    {
        // Arrange
        var cut = Render<ToastRegion>();
        await cut.InvokeAsync(() => Toasts.Show(Overlays.ToastTitle.Default));

        // Act
        await cut.Find(".toast-region").FocusInAsync(new FocusEventArgs());
        await cut.InvokeAsync(() => Time.Advance(Overlays.ToastLifetime * 2));

        // Assert
        cut.FindAll("li").Should().ContainSingle();
    }

    [Fact]
    public async Task Given_Focus_Left_It_The_Toasts_Time_Runs_Again()
    {
        // Arrange
        var cut = Render<ToastRegion>();
        await cut.InvokeAsync(() => Toasts.Show(Overlays.ToastTitle.Default));
        await cut.Find(".toast-region").FocusInAsync(new FocusEventArgs());

        // Act
        await cut.Find(".toast-region").FocusOutAsync(new FocusEventArgs());
        await cut.InvokeAsync(() => Time.Advance(Overlays.ToastLifetime));

        // Assert
        cut.FindAll("li").Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Click_On_Dismiss_The_Toast_Leaves_At_Once()
    {
        // Arrange
        var cut = Render<ToastRegion>();
        await cut.InvokeAsync(() => Toasts.Show(Overlays.ToastTitle.Default));

        // Act
        await cut.Find("li button.toast-dismiss").ClickAsync(new MouseEventArgs());

        // Assert
        cut.FindAll("li").Should().BeEmpty();
        Toasts.Toasts.Should().BeEmpty();
    }

    [Fact]
    public void It_Keeps_Track_Of_Where_Focus_Came_From_As_It_Enters()
    {
        // Act
        var cut = Render<ToastRegion>();

        // Assert
        Overlay.VerifyInvoke("trackFocusOrigin").Assert.Targets(cut.Find(".toast-region").ReferenceId);
    }

    [Theory]
    [InlineData("button.toast-dismiss")]
    [InlineData("button.toast-action")]
    public async Task Given_A_Toast_Left_By_Its_Own_Button_Focus_Returns_To_Where_It_Came_From(string button)
    {
        // Arrange
        var cut = Render<ToastRegion>();
        var region = cut.Find(".toast-region").ReferenceId;
        var action = RecordedAction(Overlays.ToastActionText, []);
        await cut.InvokeAsync(() => Toasts.Show(Overlays.ToastTitle.Default, action: action));

        // Act
        await cut.Find($"li {button}").ClickAsync(new MouseEventArgs());

        // Assert
        Overlay.VerifyInvoke("returnFocus").Assert.Targets(region);
    }

    [Fact]
    public async Task Given_A_Toast_Whose_Time_Ran_Out_Focus_Stays_Where_It_Is()
    {
        // Arrange
        var cut = Render<ToastRegion>();
        await cut.InvokeAsync(() => Toasts.Show(Overlays.ToastTitle.Default));

        // Act
        await cut.InvokeAsync(() => Time.Advance(Overlays.ToastLifetime));

        // Assert
        cut.FindAll("li").Should().BeEmpty();
        Overlay.VerifyNotInvoke("returnFocus");
    }

    [Fact]
    public async Task Given_A_Click_On_The_Action_It_Runs_And_The_Toast_Leaves()
    {
        // Arrange
        var steps = new List<string>();
        var cut = Render<ToastRegion>();
        var action = RecordedAction(Overlays.ToastActionText, steps);
        await cut.InvokeAsync(() => Toasts.Show(Overlays.ToastTitle.Default, action: action));

        // Act
        await cut.Find("li button.toast-action").ClickAsync(new MouseEventArgs());

        // Assert
        steps.Should().Equal(Overlays.ToastActionText);
        cut.FindAll("li").Should().BeEmpty();
    }

    [Fact]
    public async Task Given_The_Last_Toast_Left_Under_The_Pointer_The_Next_Toast_Still_Leaves_In_Time()
    {
        // Arrange
        var cut = Render<ToastRegion>();
        await cut.InvokeAsync(() => Toasts.Show(Overlays.ToastTitle.Default));
        await cut.Find(".toast-region").PointerEnterAsync(new PointerEventArgs());
        await cut.Find("li button.toast-dismiss").ClickAsync(new MouseEventArgs());

        // Act
        await cut.InvokeAsync(() => Toasts.Show(Overlays.ToastDescription));
        await cut.InvokeAsync(() => Time.Advance(Overlays.ToastLifetime));

        // Assert
        cut.FindAll("li").Should().BeEmpty();
    }

    [Fact]
    public async Task Given_It_Leaves_The_Page_While_Paused_The_Toasts_Time_Runs_Again()
    {
        // Arrange
        var cut = Render<ToastRegion>();
        await cut.InvokeAsync(() => Toasts.Show(Overlays.ToastTitle.Default));
        await cut.Find(".toast-region").PointerEnterAsync(new PointerEventArgs());

        // Act
        await DisposeComponentsAsync();
        Time.Advance(Overlays.ToastLifetime);

        // Assert
        Toasts.Toasts.Should().BeEmpty();
    }

    [Fact]
    public void Given_A_Class_And_Attributes_They_Land_On_The_Region()
    {
        // Act
        var cut = Render<ToastRegion>(parameters => parameters
            .Add(region => region.Class, Overlays.CssClass)
            .AddUnmatched("data-testid", Overlays.CssClass));

        // Assert
        cut.Find(".toast-region").ClassList.Should().Equal("toast-region", Overlays.CssClass);
        cut.Find(".toast-region").GetAttribute("data-testid").Should().Be(Overlays.CssClass);
    }

    [Fact]
    public async Task Given_A_Region_That_Came_Later_It_Alone_Shows_The_Toasts()
    {
        // Arrange
        var cut = Render(builder =>
        {
            builder.OpenComponent<ToastRegion>(0);
            builder.AddComponentParameter(1, nameof(ToastRegion.Class), Overlays.CssClass);
            builder.CloseComponent();
            builder.OpenComponent<ToastRegion>(2);
            builder.CloseComponent();
        });

        // Act
        await cut.InvokeAsync(() => Toasts.Show(Overlays.ToastTitle.Default));

        // Assert
        cut.FindAll($".{Overlays.CssClass} .toast").Should().BeEmpty();
        cut.FindAll(".toast").Should().ContainSingle();
    }
}
