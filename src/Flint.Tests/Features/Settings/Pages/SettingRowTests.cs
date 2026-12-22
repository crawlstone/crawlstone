using Flint.Components.Ui.Overlays;
using Flint.Features.Searching;
using Flint.Features.Settings;
using Flint.Features.Settings.Pages;
using Flint.Infrastructure.Callers;
using Flint.Infrastructure.Settings;
using Flint.Tests.Features.Settings.Support;
using Microsoft.Extensions.DependencyInjection;

namespace Flint.Tests.Features.Settings.Pages;

// A setting never changed has version 0, which a shared host does not hand out twice
public class SettingRowTests : ComponentTestBase
{
    private static readonly SettingDefinition Concurrency = new(
        "Search:ScrapeConcurrency", [], typeof(SearchOptions).GetProperty(nameof(SearchOptions.ScrapeConcurrency))!);

    public SettingRowTests()
    {
        Services.AddSingleton<ISettingsEditor>(new StubSettingsEditor());
        Services.AddSingleton<ToastService>();
    }

    [Fact]
    public void Given_A_Never_Changed_Setting_A_Change_From_Elsewhere_Warns_While_Typing()
    {
        // Arrange
        var cut = RenderRow();
        cut.Find("input").Input("7");

        // Act
        cut.Render(parameters => parameters.Add(row => row.State, StateOf(version: 1, value: "9")));

        // Assert
        cut.Find(".setting-elsewhere").TextContent.Should().Contain("Your input is kept.");
        cut.Find("input").GetAttribute("value").Should().Be("7");
    }

    [Fact]
    public void Given_A_Never_Changed_Setting_The_First_Render_Warns_Of_Nothing()
    {
        // Act
        var cut = RenderRow();

        // Assert
        cut.FindAll(".setting-elsewhere").Should().BeEmpty();
    }

    private IRenderedComponent<SettingRow> RenderRow() =>
        Render<SettingRow>(parameters => parameters
            .Add(row => row.State, StateOf(version: 0, value: "5"))
            .Add(row => row.By, new Caller(CallerKind.User, null, "Anna Gruber")));

    private static SettingState StateOf(int version, string value) =>
        new(Concurrency, version)
        {
            Value = value,
            Default = "5"
        };
}
