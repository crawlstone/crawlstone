using Crawlstone.Common.Browser;
using Crawlstone.Components.Jobs;
using Crawlstone.Dashboard.Components.Jobs;
using Crawlstone.Components.Layout;
using Crawlstone.Components.Settings;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Tests.Components.Layout;

public class HeadingFocusTests : ComponentTestBase
{
    private const string Focus = "focusHeading";

    private readonly BunitJSModuleInterop _browser;

    public HeadingFocusTests() => _browser = JSInterop.SetupModule(BrowserModule.ModulePath);

    private int Moves => _browser.Invocations.Count(invocation => invocation.Identifier == Focus);

    [Fact]
    public void Given_A_Page_Somebody_Arrives_At_Its_Heading_Takes_The_Focus()
    {
        // Act
        RenderAt<SettingsPage>();

        // Assert
        Moves.Should().Be(1);
    }

    [Fact]
    public void Given_Another_Page_Its_Heading_Takes_The_Focus()
    {
        // Arrange
        var cut = RenderAt<SettingsPage>();

        // Act
        ArriveAt<JobsPage>(cut);

        // Assert
        Moves.Should().Be(2);
    }

    [Fact]
    public void Given_Another_Value_Of_The_Route_The_Heading_Takes_The_Focus()
    {
        // Arrange
        var cut = RenderAt<SettingsPage>("fetching");

        // Act
        ArriveAt<SettingsPage>(cut, "webhooks");

        // Assert
        Moves.Should().Be(2);
    }

    [Fact]
    public void Given_Only_Another_Query_The_Focus_Stays()
    {
        // Arrange
        var cut = RenderAt<SettingsPage>("fetching");

        // Act
        ArriveAt<SettingsPage>(cut, "fetching");

        // Assert
        Moves.Should().Be(1);
    }

    private static RouteData RouteOf<TPage>(string? section) =>
        new(typeof(TPage), section is null
            ? new Dictionary<string, object?>()
            : new Dictionary<string, object?> { ["Section"] = section });

    private IRenderedComponent<HeadingFocus> RenderAt<TPage>(string? section = null) =>
        Render<HeadingFocus>(parameters => parameters.Add(focus => focus.RouteData, RouteOf<TPage>(section)));

    private static void ArriveAt<TPage>(IRenderedComponent<HeadingFocus> cut, string? section = null) =>
        cut.Render(parameters => parameters.Add(focus => focus.RouteData, RouteOf<TPage>(section)));
}
