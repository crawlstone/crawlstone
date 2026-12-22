using Flint.Features.Settings.Pages;
using Flint.Tests.Features.Settings.Support;

namespace Flint.Tests.Features.Settings.Pages;

public class SettingTestTests : ComponentTestBase
{
    private const string Found = "Brave answered in 0.4 s.";

    private readonly StubSettingsTest _test = new("Search:Brave:ApiKey");

    private IRenderedComponent<SettingTest> RenderTest(bool disabled = false) =>
        Render<SettingTest>(parameters => parameters
            .Add(part => part.Test, _test)
            .Add(part => part.Revision, 1)
            .Add(part => part.Disabled, disabled));

    [Theory]
    [InlineData(true, "success")]
    [InlineData(false, "danger")]
    public async Task Given_A_Click_It_Shows_What_The_Test_Found(bool works, string tone)
    {
        // Arrange
        var cut = RenderTest();
        _test.Finds(works, Found);

        // Act
        await cut.Find("button").ClickAsync();

        // Assert
        cut.Find("[role=status]").TextContent.Trim().Should().Be(Found);
        cut.Find("[role=status] [data-tone]").GetAttribute("data-tone").Should().Be(tone);
    }

    [Fact]
    public async Task Given_A_Double_Click_There_Is_One_Test()
    {
        // Arrange
        var cut = RenderTest();
        var button = cut.Find("button");

        // Act
        var first = button.ClickAsync();
        var second = cut.Find("button").ClickAsync();
        _test.Finds(true, Found);
        await Task.WhenAll(first, second);

        // Assert
        _test.Runs.Should().Be(1);
    }

    [Fact]
    public void Given_Settings_That_Name_Nothing_There_Is_No_Button()
    {
        // Arrange
        _test.IsReady = false;

        // Act
        var cut = RenderTest();

        // Assert
        cut.FindAll("button").Should().BeEmpty();
    }

    [Fact]
    public void Given_Unsaved_Input_The_Button_Is_Off()
    {
        // Act
        var cut = RenderTest(disabled: true);

        // Assert
        cut.Find("button").HasAttribute("disabled").Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_Changed_Setting_The_Old_Result_Goes()
    {
        // Arrange
        var cut = RenderTest();
        _test.Finds(true, Found);
        await cut.Find("button").ClickAsync();

        // Act
        cut.Render(parameters => parameters.Add(part => part.Revision, 2));

        // Assert
        cut.Find("[role=status]").TextContent.Trim().Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Setting_Changed_While_It_Runs_The_Test_Is_Given_Up_And_Can_Start_Again()
    {
        // Arrange
        var cut = RenderTest();
        var running = cut.Find("button").ClickAsync();

        // Act
        cut.Render(parameters => parameters.Add(part => part.Revision, 2));
        await running;
        _test.Finds(true, Found);
        await cut.Find("button").ClickAsync();

        // Assert
        cut.Find("[role=status]").TextContent.Trim().Should().Be(Found);
    }
}
