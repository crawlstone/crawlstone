using Crawlstone.Components.Settings;
using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Engine.Settings.Results;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Tests.Components.Settings;

public class SettingFieldTests : ComponentTestBase
{
    private static readonly EditableSetting Plain = new("Sample", "Sample", "What it is.");

    private static readonly EditableSetting Count = Plain with { Unit = "ms" };

    private static readonly EditableSetting Mode = Plain with
    {
        Choices = [new("Blocked", "Where it is needed"), new("Never", "Never at all")]
    };

    private readonly List<string?> _typed = [];

    public SettingFieldTests() => Services.AddSingleton(TimeProvider.System);

    [Fact]
    public async Task Given_A_Switch_A_Click_Turns_It()
    {
        // Arrange
        var cut = RenderField(Plain, SettingKind.Switch, "true");
        var before = cut.Find("[role=switch]").GetAttribute("aria-checked");

        // Act
        await cut.Find("[role=switch]").ClickAsync(new MouseEventArgs { Detail = 1 });

        // Assert
        before.Should().Be("true");
        _typed.Should().Equal("false");
    }

    [Fact]
    public void Given_A_Number_Its_Unit_Stands_Beside_It_And_Is_Read_With_It()
    {
        // Act
        var cut = RenderField(Count, SettingKind.Number, "250");

        // Assert
        var unit = cut.Find(".form-field-unit");
        unit.TextContent.Should().Be("ms");
        cut.Find("input").GetAttribute("inputmode").Should().Be("decimal");
        cut.Find("input").GetAttribute("aria-describedby").Should().StartWith(unit.Id);
    }

    [Fact]
    public async Task Given_A_Choice_Its_Words_Are_Offered_And_Its_Value_Is_Taken()
    {
        // Arrange
        var cut = RenderField(Mode, SettingKind.Choice, "Blocked");
        var shown = cut.Find("[role=combobox]").TextContent.Trim();

        // Act
        await cut.FindAll("[role=option]")[1].ClickAsync(new MouseEventArgs { Detail = 1 });

        // Assert
        shown.Should().Be("Where it is needed");
        _typed.Should().Equal("Never");
    }

    [Fact]
    public void Given_A_Secret_It_Is_Hidden()
    {
        // Act
        var cut = RenderField(Plain with { IsSecret = true }, SettingKind.Secret, "");

        // Assert
        cut.Find("input").GetAttribute("type").Should().Be("password");
        cut.Find(".form-field-description").TextContent.Should().Be("What it is.");
    }

    [Theory]
    [InlineData(SettingKind.Text, "x", "Configured")]
    [InlineData(SettingKind.Text, "", "Not configured")]
    [InlineData(SettingKind.Secret, "x", "Configured")]
    [InlineData(SettingKind.Secret, "", "Not configured")]
    public void Given_A_Setting_That_May_Be_Empty_It_Says_Whether_It_Is_Configured(
        SettingKind kind, string value, string words)
    {
        // Act
        var cut = RenderField(Plain, kind, value);

        // Assert
        cut.Find(".form-field-mark").TextContent.Trim().Should().Be(words);
    }

    [Theory]
    [InlineData(SettingKind.Switch, "false")]
    [InlineData(SettingKind.Number, "250")]
    public void Given_A_Setting_That_Always_Has_A_Value_It_Says_Nothing(SettingKind kind, string value)
    {
        // Act
        var cut = RenderField(Plain, kind, value);

        // Assert
        cut.FindAll(".form-field-mark").Should().BeEmpty();
    }

    private IRenderedComponent<SettingField> RenderField(
        EditableSetting setting, SettingKind kind, string value)
    {
        var state = new SettingState(setting, value, IsSet: value.Length > 0)
        {
            Kind = kind
        };

        return Render<SettingField>(parameters => parameters
            .Add(field => field.Id, "sample")
            .Add(field => field.State, state)
            .Add(field => field.Value, value)
            .Add(field => field.ValueChanged, _typed.Add));
    }
}
