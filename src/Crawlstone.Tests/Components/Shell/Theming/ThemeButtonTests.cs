using Crawlstone.Components.Shell.Navigation;
using Crawlstone.Components.Shell.Theming;
using Crawlstone.Tests.Components.Shell.Support;

namespace Crawlstone.Tests.Components.Shell.Theming;

public class ThemeButtonTests : ShellTestBase
{
    [Fact]
    public async Task Given_The_System_Theme_A_Click_Shows_The_Light_One()
    {
        // Arrange
        var module = JSInterop.SetupModule(ThemeButton.ModulePath);
        var cut = RenderShellAt(NavEntries.Home);

        // Act
        await cut.Find("[aria-label='Switch to the light theme']").ClickAsync();

        // Assert
        module.VerifyInvoke("setTheme").Arguments.Should().Equal("light");
        cut.FindAll("[aria-label='Switch to the dark theme']").Should().ContainSingle();
    }
}
