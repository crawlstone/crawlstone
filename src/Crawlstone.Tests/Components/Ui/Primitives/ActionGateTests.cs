using Crawlstone.Components.Ui.Primitives;

namespace Crawlstone.Tests.Components.Ui.Primitives;

// The renders and their acknowledgements by hand, since bUnit acknowledges each render at once
public class ActionGateTests : UnitTestBase
{
    private readonly ActionGate _gate;

    private int _runs;

    private int _rendersAsked;

    public ActionGateTests() => _gate = new ActionGate(() => _rendersAsked++);

    [Fact]
    public async Task Given_An_Action_That_Runs_It_Starts_No_Second_Time()
    {
        // Arrange
        var work = new TaskCompletionSource();
        var first = _gate.RunAsync(() => CountAsync(work.Task));

        // Act
        var second = _gate.RunAsync(() => CountAsync(work.Task));

        // Assert
        _runs.Should().Be(1);
        work.SetResult();
        await Task.WhenAll(first, second);
    }

    [Fact]
    public async Task Given_An_Outcome_Not_Rendered_Yet_The_Action_Starts_No_Second_Time()
    {
        // Arrange
        await PressAsync();

        // Act
        await PressAsync();

        // Assert
        _runs.Should().Be(1);
        _rendersAsked.Should().Be(1);
    }

    [Fact]
    public async Task Given_An_Outcome_On_Its_Way_To_The_Browser_The_Action_Starts_No_Second_Time()
    {
        // Arrange
        await PressAsync();
        _gate.RenderBegins();

        // Act
        await PressAsync();

        // Assert
        _runs.Should().Be(1);
    }

    [Fact]
    public async Task Given_Only_An_Earlier_Render_Was_Shown_The_Action_Starts_No_Second_Time()
    {
        // Arrange
        _gate.RenderBegins();
        await PressAsync();
        _gate.RenderBegins();
        _gate.RenderShown();

        // Act
        await PressAsync();

        // Assert
        _runs.Should().Be(1);
    }

    [Fact]
    public async Task Given_The_Outcome_Was_Shown_The_Action_Runs_Again()
    {
        // Arrange
        _gate.RenderBegins();
        await PressAsync();
        _gate.RenderBegins();
        _gate.RenderShown();
        _gate.RenderShown();

        // Act
        await PressAsync();

        // Assert
        _runs.Should().Be(2);
    }

    [Fact]
    public async Task Given_An_Action_That_Fails_It_Throws_On_And_Runs_Again()
    {
        // Arrange
        var failing = () => _gate.RunAsync(() => Task.FromException(new InvalidOperationException()));

        // Act
        await failing.Should().ThrowAsync<InvalidOperationException>();
        await PressAsync();

        // Assert
        _runs.Should().Be(1);
    }

    [Fact]
    public async Task Given_An_Action_Of_One_Key_Runs_That_Of_Another_Starts()
    {
        // Arrange
        var work = new TaskCompletionSource();
        var first = _gate.RunAsync("test", () => CountAsync(work.Task));

        // Act
        var second = _gate.RunAsync("test", () => CountAsync(work.Task));
        await _gate.RunAsync("disable", () => CountAsync(Task.CompletedTask));

        // Assert
        _runs.Should().Be(2);
        work.SetResult();
        await Task.WhenAll(first, second);
    }

    [Fact]
    public async Task Given_Its_Component_Is_Gone_Nothing_Starts()
    {
        // Arrange
        _gate.Dispose();

        // Act
        await PressAsync();

        // Assert
        _runs.Should().Be(0);
    }

    private Task PressAsync() => _gate.RunAsync(() => CountAsync(Task.CompletedTask));

    private Task CountAsync(Task work)
    {
        _runs++;
        return work;
    }
}
