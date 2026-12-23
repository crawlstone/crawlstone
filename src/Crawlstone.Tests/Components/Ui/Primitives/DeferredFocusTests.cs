using Crawlstone.Components.Ui.Primitives;

namespace Crawlstone.Tests.Components.Ui.Primitives;

public class DeferredFocusTests
{
    private readonly DeferredFocus _focus = new();

    private int _moved;

    [Fact]
    public async Task Given_An_Older_Render_Shown_Late_The_Focus_Waits()
    {
        // Arrange
        _focus.RenderBegins();
        _focus.Ask(Move);
        _focus.RenderShown();

        // Act
        await _focus.ApplyAsync();

        // Assert
        _moved.Should().Be(0);
    }

    [Fact]
    public async Task Given_The_Render_After_The_Request_Shown_The_Focus_Moves_Once()
    {
        // Arrange
        _focus.RenderBegins();
        _focus.Ask(Move);
        _focus.RenderBegins();
        _focus.RenderShown();
        _focus.RenderShown();

        // Act
        await _focus.ApplyAsync();
        await _focus.ApplyAsync();

        // Assert
        _moved.Should().Be(1);
    }

    private ValueTask Move()
    {
        _moved++;
        return ValueTask.CompletedTask;
    }
}
