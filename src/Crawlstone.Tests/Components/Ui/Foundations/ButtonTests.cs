using Crawlstone.Components.Ui.Foundations;
using Crawlstone.Tests.Components.Ui.Foundations.Support;
using Microsoft.AspNetCore.Components.Web;

namespace Crawlstone.Tests.Components.Ui.Foundations;

public class ButtonTests : FoundationsTestBase
{
    [Fact]
    public void Renders_A_Plain_Button_With_Its_Content()
    {
        // Act
        var cut = Render<Button>(parameters => parameters.AddChildContent(Foundations.ActionLabel));

        // Assert
        cut.Find("button").GetAttribute("type").Should().Be("button");
        cut.Find("button").GetAttribute("data-variant").Should().Be("default");
        cut.Find("button").GetAttribute("data-size").Should().Be("default");
        cut.Find("button").HasAttribute("disabled").Should().BeFalse();
        cut.Find("button").TextContent.Trim().Should().Be(Foundations.ActionLabel);
    }

    [Theory]
    [InlineData(ButtonVariant.Default, "default")]
    [InlineData(ButtonVariant.Secondary, "secondary")]
    [InlineData(ButtonVariant.Outline, "outline")]
    [InlineData(ButtonVariant.Ghost, "ghost")]
    [InlineData(ButtonVariant.Link, "link")]
    [InlineData(ButtonVariant.Destructive, "destructive")]
    public void Given_A_Variant_It_Sets_The_Variant_Attribute(ButtonVariant variant, string expected)
    {
        // Act
        var cut = Render<Button>(parameters => parameters.Add(button => button.Variant, variant));

        // Assert
        cut.Find("button").GetAttribute("data-variant").Should().Be(expected);
    }

    [Theory]
    [InlineData(ButtonSize.ExtraSmall, "extra-small")]
    [InlineData(ButtonSize.Small, "small")]
    [InlineData(ButtonSize.Default, "default")]
    [InlineData(ButtonSize.Large, "large")]
    public void Given_A_Size_It_Sets_The_Size_Attribute(ButtonSize size, string expected)
    {
        // Act
        var cut = Render<Button>(parameters => parameters.Add(button => button.Size, size));

        // Assert
        cut.Find("button").GetAttribute("data-size").Should().Be(expected);
    }

    [Theory]
    [InlineData(ButtonType.Submit, "submit")]
    [InlineData(ButtonType.Reset, "reset")]
    public void Given_A_Type_It_Sets_The_Button_Type(ButtonType type, string expected)
    {
        // Act
        var cut = Render<Button>(parameters => parameters.Add(button => button.Type, type));

        // Assert
        cut.Find("button").GetAttribute("type").Should().Be(expected);
    }

    [Fact]
    public async Task Given_A_Click_It_Raises_OnClick()
    {
        // Arrange
        var clicks = 0;
        var cut = Render<Button>(parameters => parameters.Add(button => button.OnClick, () => clicks++));

        // Act
        await cut.Find("button").ClickAsync(new MouseEventArgs());

        // Assert
        clicks.Should().Be(1);
    }

    [Fact]
    public async Task Given_Disabled_It_Is_Disabled_And_Ignores_Clicks()
    {
        // Arrange
        var clicks = 0;

        var cut = Render<Button>(parameters => parameters
            .Add(button => button.Disabled, true)
            .Add(button => button.OnClick, () => clicks++));

        // Act
        await cut.Find("button").ClickAsync(new MouseEventArgs());

        // Assert
        cut.Find("button").HasAttribute("disabled").Should().BeTrue();
        clicks.Should().Be(0);
    }

    [Fact]
    public void Given_Loading_It_Stays_Focusable_And_Says_It_Is_Busy()
    {
        // Act
        var cut = Render<Button>(parameters => parameters
            .Add(button => button.Loading, true)
            .AddChildContent(Foundations.ActionLabel));

        // Assert
        cut.Find("button").HasAttribute("disabled").Should().BeFalse();
        cut.Find("button").GetAttribute("aria-busy").Should().Be("true");
        cut.Find("button").GetAttribute("aria-disabled").Should().Be("true");
        cut.Find("button").TextContent.Trim().Should().Be(Foundations.ActionLabel);

        cut.Find("button .spinner").GetAttribute("aria-hidden").Should().Be("true");
    }

    [Fact]
    public async Task Given_Loading_A_Click_Does_Nothing()
    {
        // Arrange
        var clicks = 0;

        var cut = Render<Button>(parameters => parameters
            .Add(button => button.Loading, true)
            .Add(button => button.OnClick, () => clicks++));

        // Act
        await cut.Find("button").ClickAsync(new MouseEventArgs());

        // Assert
        clicks.Should().Be(0);
    }

    [Fact]
    public void Given_An_Href_It_Renders_A_Link_Styled_As_A_Button()
    {
        // Act
        var cut = Render<Button>(parameters => parameters
            .Add(button => button.Href, Foundations.LinkPath)
            .Add(button => button.Variant, ButtonVariant.Outline)
            .AddChildContent(Foundations.ActionLabel));

        // Assert
        cut.FindAll("button").Should().BeEmpty();

        cut.Find("a.button").GetAttribute("href").Should().Be(Foundations.LinkPath);
        cut.Find("a.button").GetAttribute("data-variant").Should().Be("outline");
        cut.Find("a.button").HasAttribute("aria-disabled").Should().BeFalse();
    }

    [Fact]
    public void Given_A_Disabled_Link_It_Leads_Nowhere()
    {
        // Act
        var cut = Render<Button>(parameters => parameters
            .Add(button => button.Href, Foundations.LinkPath)
            .Add(button => button.Disabled, true));

        // Assert
        cut.Find("a").HasAttribute("href").Should().BeFalse();
        cut.Find("a").GetAttribute("aria-disabled").Should().Be("true");
    }

    [Fact]
    public void Given_A_Loading_Link_It_Keeps_Its_Address_And_Says_It_Is_Busy()
    {
        // Act
        var cut = Render<Button>(parameters => parameters
            .Add(button => button.Href, Foundations.LinkPath)
            .Add(button => button.Loading, true));

        // Assert
        cut.Find("a").GetAttribute("href").Should().Be(Foundations.LinkPath);
        cut.Find("a").GetAttribute("aria-busy").Should().Be("true");
        cut.Find("a").GetAttribute("aria-disabled").Should().Be("true");
    }

    [Fact]
    public async Task Given_A_Loading_Link_A_Click_Does_Nothing()
    {
        // Arrange
        var clicks = 0;

        var cut = Render<Button>(parameters => parameters
            .Add(button => button.Href, Foundations.LinkPath)
            .Add(button => button.Loading, true)
            .Add(button => button.OnClick, () => clicks++));

        // Act
        await cut.Find("a").ClickAsync(new MouseEventArgs());

        // Assert
        clicks.Should().Be(0);
    }

    [Fact]
    public void Given_A_Class_And_Attributes_They_Land_On_The_Root()
    {
        // Act
        var cut = Render<Button>(parameters => parameters
            .Add(button => button.Class, Foundations.CssClass)
            .AddUnmatched("title", Foundations.ActionLabel)
            .AddUnmatched("data-section", Foundations.LinkPath));

        // Assert
        cut.Find("button").ClassList.Should().Equal("button", Foundations.CssClass);
        cut.Find("button").GetAttribute("title").Should().Be(Foundations.ActionLabel);
        cut.Find("button").GetAttribute("data-section").Should().Be(Foundations.LinkPath);
    }

    [Fact]
    public async Task Given_Focus_Asked_The_Button_Takes_It()
    {
        // Arrange
        var cut = Render<Button>(parameters => parameters.AddChildContent(Foundations.ActionLabel));
        var control = cut.Find("button").ReferenceId;

        // Act
        await cut.InvokeAsync(async () => await cut.Instance.FocusAsync());

        // Assert
        JSInterop.FocusedReferenceId.Should().Be(control);
    }

    [Fact]
    public async Task Given_An_Href_Focus_Asked_The_Link_Takes_It()
    {
        // Arrange
        var cut = Render<Button>(parameters => parameters
            .Add(button => button.Href, Foundations.LinkPath)
            .AddChildContent(Foundations.ActionLabel));

        var control = cut.Find("a").ReferenceId;

        // Act
        await cut.InvokeAsync(async () => await cut.Instance.FocusAsync());

        // Assert
        JSInterop.FocusedReferenceId.Should().Be(control);
    }

    [Fact]
    public async Task Given_No_Render_Yet_Focus_Asked_Does_Nothing()
    {
        // Arrange
        var button = new Button();

        // Act & Assert
        await button.Invoking(async unrendered => await unrendered.FocusAsync()).Should().NotThrowAsync();
    }

    [Fact]
    public async Task Given_An_Action_That_Runs_A_Second_Click_Does_Nothing()
    {
        // Arrange
        var clicks = 0;
        var work = new TaskCompletionSource();
        var cut = Render<Button>(parameters => parameters.Add(button => button.OnClick, () =>
        {
            clicks++;
            return work.Task;
        }));

        var first = cut.Find("button").ClickAsync(new MouseEventArgs());

        // Act
        var second = cut.Find("button").ClickAsync(new MouseEventArgs());

        // Assert
        clicks.Should().Be(1);
        await cut.InvokeAsync(work.SetResult);
        await Task.WhenAll(first, second);
    }

    [Fact]
    public async Task Given_An_Outcome_That_Was_Shown_The_Next_Click_Runs_The_Action_Again()
    {
        // Arrange
        var clicks = 0;
        var cut = Render<Button>(parameters => parameters.Add(button => button.OnClick, () => clicks++));
        await cut.Find("button").ClickAsync(new MouseEventArgs());

        // Act
        await cut.Find("button").ClickAsync(new MouseEventArgs());

        // Assert
        clicks.Should().Be(2);
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 1)]
    public async Task Given_The_Second_Click_Of_A_Double_Click_It_Counts_Only_Where_Every_Press_Does(
        bool repeats, int expected)
    {
        // Arrange
        var clicks = 0;

        var cut = Render<Button>(parameters => parameters
            .Add(button => button.Repeats, repeats)
            .Add(button => button.OnClick, () => clicks++));

        // Act
        await cut.Find("button").ClickAsync(new MouseEventArgs { Detail = 2 });

        // Assert
        clicks.Should().Be(expected);
    }

    [Fact]
    public async Task Given_A_Repeating_Button_A_Click_Counts_While_Its_Action_Runs()
    {
        // Arrange
        var clicks = 0;
        var work = new TaskCompletionSource();

        var cut = Render<Button>(parameters => parameters
            .Add(button => button.Repeats, true)
            .Add(button => button.OnClick, () =>
            {
                clicks++;
                return work.Task;
            }));

        var first = cut.Find("button").ClickAsync(new MouseEventArgs());

        // Act
        var second = cut.Find("button").ClickAsync(new MouseEventArgs());

        // Assert
        clicks.Should().Be(2);
        await cut.InvokeAsync(work.SetResult);
        await Task.WhenAll(first, second);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("/jobs")]
    public void Given_A_Repeating_Button_It_Tells_The_Page_Script(string? href)
    {
        // Act
        var cut = Render<Button>(parameters => parameters
            .Add(button => button.Repeats, true)
            .Add(button => button.Href, href));

        // Assert
        cut.Find(".button").GetAttribute("data-repeats").Should().Be("true");
    }
}
