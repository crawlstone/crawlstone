using Crawlstone.Common.Navigation;
using Crawlstone.Dashboard.Browser;
using Crawlstone.Dashboard.Components.Layout;
using Crawlstone.Ui;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Tests.Components.Layout;

public class CommandCenterTests : ComponentTestBase
{
    protected override void InitializeComponentServices() => Services.AddUi();

    [Fact]
    public async Task Given_The_Palette_Opened_It_Lists_Every_Page_And_The_Actions()
    {
        // Arrange
        var cut = RenderCenter();

        // Act
        await cut.InvokeAsync(cut.Instance.OpenPalette);
        var commands = cut.FindAll(".command-item-text").Select(item => item.TextContent);

        // Assert
        commands.Should().Equal(
            [.. NavEntries.All.Select(entry => entry.Title), "Account",
                "Issue API key", "New scrape", "Show keyboard shortcuts"]);
    }

    [Fact]
    public async Task Given_A_Command_Run_It_Opens_Its_Page()
    {
        // Arrange
        var cut = RenderCenter();
        await cut.InvokeAsync(cut.Instance.OpenPalette);

        // Act
        await cut.FindAll(".command-item").Single(item => item.TextContent.Contains("New scrape")).ClickAsync();

        // Assert
        Services.GetRequiredService<NavigationManager>().Uri.Should().EndWith("/playground");
    }

    [Fact]
    public async Task Given_The_Account_Chosen_Its_Page_Opens()
    {
        // Arrange
        var cut = RenderCenter();
        await cut.InvokeAsync(cut.Instance.OpenPalette);

        // Act
        await cut.FindAll(".command-item").Single(item => item.TextContent.Contains("Account")).ClickAsync();

        // Assert
        Services.GetRequiredService<NavigationManager>().Uri.Should().EndWith("/account");
    }

    [Fact]
    public async Task Given_A_Letter_After_G_Its_Page_Opens()
    {
        // Arrange
        var cut = RenderCenter();

        // Act
        await cut.InvokeAsync(() => cut.Instance.GoToAsync("j"));

        // Assert
        Services.GetRequiredService<NavigationManager>().Uri.Should().EndWith("/jobs");
    }

    [Fact]
    public void Given_Every_Page_Its_Letter_Is_Its_Own()
    {
        // Act
        var letters = NavEntries.All.Select(entry => entry.Shortcut);

        // Assert
        letters.Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public async Task Given_The_Shortcuts_Asked_For_The_Sheet_Lists_Them()
    {
        // Arrange
        var cut = RenderCenter();

        // Act
        await cut.InvokeAsync(cut.Instance.OpenShortcutsAsync);

        // Assert
        cut.FindAll(".shortcut").Should().HaveCount(NavEntries.All.Count + 3);
    }

    [Fact]
    public async Task Given_The_Shortcuts_Asked_For_The_Sheet_Opens_On_Its_Close_Button()
    {
        // Arrange
        var cut = RenderCenter();

        // Act
        await cut.InvokeAsync(cut.Instance.OpenShortcutsAsync);

        // Assert
        cut.Find(".dialog-close").HasAttribute("autofocus").Should().BeTrue();
    }

    [Fact]
    public async Task Given_The_Single_Key_Switch_Turned_Off_The_Browser_Is_Told()
    {
        // Arrange
        var module = JSInterop.SetupModule(CommandKeysModule.ModulePath);
        module.Mode = JSRuntimeMode.Loose;
        module.Setup<bool>("singleKeysEnabled").SetResult(true);
        var cut = RenderCenter();
        await cut.InvokeAsync(cut.Instance.OpenShortcutsAsync);

        // Act
        await cut.Find(".shortcuts [role=switch]").ClickAsync();

        // Assert
        module.VerifyInvoke("setSingleKeys").Arguments[0].Should().Be(false);
    }

    private IRenderedComponent<CommandCenter> RenderCenter() =>
        Render<CommandCenter>(center => center
            .Add(it => it.Pages, CommandPages.All)
            .Add(it => it.Actions, CommandPages.Actions));
}
