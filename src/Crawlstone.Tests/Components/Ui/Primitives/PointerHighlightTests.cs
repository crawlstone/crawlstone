using Crawlstone.Components.Ui.Primitives;
using Crawlstone.Tests.Components.Ui.Primitives.Support;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Tests.Components.Ui.Primitives;

public class PointerHighlightTests : PrimitivesTestBase
{
    [Fact]
    public async Task Given_The_Same_List_It_Watches_It_Once()
    {
        // Arrange
        var pointer = SetUpPointer();
        var list = new ElementReference(Foundations.CssClass);
        await using var highlight = new PointerHighlight(JSInterop.JSRuntime, new PointerTarget());

        // Act
        await highlight.WatchAsync(list);
        await highlight.WatchAsync(list);

        // Assert
        pointer.Invocations["watch"].Should().ContainSingle();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task It_Asks_To_Hear_Of_A_Leave_Only_When_The_Target_Takes_One(bool takesLeave)
    {
        // Arrange
        var pointer = SetUpPointer();
        var target = new PointerTarget { Left = takesLeave ? _ => Task.CompletedTask : null };
        await using var highlight = new PointerHighlight(JSInterop.JSRuntime, target);

        // Act
        await highlight.WatchAsync(new ElementReference(Foundations.CssClass));

        // Assert
        pointer.Invocations["watch"][0].Arguments[2].Should().Be(takesLeave);
    }

    [Fact]
    public async Task Given_Disposal_It_Releases_The_List()
    {
        // Arrange
        var pointer = SetUpPointer();
        var list = new ElementReference(Foundations.CssClass);
        var highlight = new PointerHighlight(JSInterop.JSRuntime, new PointerTarget());
        await highlight.WatchAsync(list);

        // Act
        await highlight.DisposeAsync();

        // Assert
        pointer.Invocations["release"].Should().ContainSingle();
    }
}
