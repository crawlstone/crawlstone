using Flint.Components.Shell;
using Flint.Tests.Components.Shell.Support;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Flint.Tests.Components.Shell;

public class PlaceholderPageTests : ShellTestBase
{
    [Fact]
    public async Task Given_A_Navigation_To_Another_Unbuilt_Page_The_Heading_Follows()
    {
        // Arrange
        var cut = Render<PlaceholderPage>();
        var navigation = Services.GetRequiredService<NavigationManager>();

        // Act
        await cut.InvokeAsync(() => navigation.NavigateTo("/playground"));

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find("h1").TextContent.Should().Be("Playground"));
    }
}
