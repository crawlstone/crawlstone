using Microsoft.AspNetCore.Components;
using Crawlstone.Components.Ui.Primitives;
using Crawlstone.Tests.Components.Ui.Primitives.Support;

namespace Crawlstone.Tests.Components.Ui.Primitives;

public class PreventedKeysTests : PrimitivesTestBase
{
    [Fact]
    public async Task Given_The_Same_Keys_On_The_Same_Element_It_Registers_Them_Once()
    {
        // Arrange
        var keyboard = SetUpKeyboard();
        var element = new ElementReference(Foundations.CssClass);
        await using var preventedKeys = new PreventedKeys(JSInterop.JSRuntime);

        // Act
        await preventedKeys.SetAsync(element, ["Home", "End"]);
        await preventedKeys.SetAsync(element, ["Home", "End"]);

        // Assert
        keyboard.RegistrationsOn(element.Id).Should().Be(1);
    }

    [Fact]
    public async Task Given_Other_Keys_It_Registers_Them_In_Place_Of_The_First()
    {
        // Arrange
        var keyboard = SetUpKeyboard();
        var element = new ElementReference(Foundations.CssClass);
        await using var preventedKeys = new PreventedKeys(JSInterop.JSRuntime);

        // Act
        await preventedKeys.SetAsync(element, ["ArrowLeft", "ArrowRight"]);
        await preventedKeys.SetAsync(element, ["ArrowUp", "ArrowDown"]);

        // Assert
        keyboard.PreventedKeysOn(element.Id).Should().Equal("ArrowUp", "ArrowDown");
    }

    [Fact]
    public async Task Given_Disposal_It_Releases_The_Element()
    {
        // Arrange
        var keyboard = SetUpKeyboard();
        var element = new ElementReference(Foundations.CssClass);
        var preventedKeys = new PreventedKeys(JSInterop.JSRuntime);
        await preventedKeys.SetAsync(element, ["Home"]);

        // Act
        await preventedKeys.DisposeAsync();

        // Assert
        keyboard.IsReleased(element.Id).Should().BeTrue();
    }

    [Fact]
    public async Task Given_Nothing_Registered_Disposal_Calls_No_Script()
    {
        // Arrange
        var preventedKeys = new PreventedKeys(JSInterop.JSRuntime);

        // Act
        await preventedKeys.DisposeAsync();

        // Assert
        JSInterop.Invocations.Should().BeEmpty();
    }
}
