using Crawlstone.Components.Gallery;
using Crawlstone.Components.Ui;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;

namespace Crawlstone.Tests.Components.Gallery;

public class GalleryPageTests : ComponentTestBase
{
    private string _environment = Environments.Development;

    protected override void InitializeComponentServices()
    {
        var environment = new HostingEnvironment
        {
            EnvironmentName = _environment
        };

        Services.AddSingleton<IHostEnvironment>(environment);
        Services.AddUi();
    }

    [Fact]
    public void Given_Development_Every_Group_Of_Components_Shows()
    {
        // Act
        var cut = Render<GalleryPage>();

        // Assert
        cut.FindAll(".gallery-section h2").Select(heading => heading.TextContent)
            .Should()
            .Equal("Buttons and marks", "Forms", "Overlays", "Navigation", "Data", "Page states");
    }

    [Fact]
    public void Given_Production_Nothing_Shows()
    {
        // Arrange
        _environment = Environments.Production;

        // Act
        var cut = Render<GalleryPage>();

        // Assert
        cut.FindAll(".gallery-section").Should().BeEmpty();
    }
}
