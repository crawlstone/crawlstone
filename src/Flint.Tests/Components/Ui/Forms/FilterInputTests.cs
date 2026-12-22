using Flint.Components.Ui.Forms;
using Flint.Tests.Components.Ui.Forms.Support;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Flint.Tests.Components.Ui.Forms;

public class FilterInputTests : FormsTestBase
{
    private static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(300);

    private readonly FakeTimeProvider _time = new();

    private readonly List<string?> _handedOn = [];

    public FilterInputTests() => Services.AddSingleton<TimeProvider>(_time);

    [Fact]
    public async Task Given_A_Pause_In_The_Typing_The_Text_Is_Handed_On_Once()
    {
        // Arrange
        var cut = RenderField();

        // Act
        var first = cut.Find("input").InputAsync("sta");
        var second = cut.Find("input").InputAsync("status");
        await cut.InvokeAsync(() => _time.Advance(Pause));
        await Task.WhenAll(first, second);

        // Assert
        _handedOn.Should().Equal("status");
    }

    [Fact]
    public async Task Given_An_Answer_That_Arrives_After_Newer_Typing_The_Typing_Stays()
    {
        // Arrange
        var cut = RenderField();
        var first = cut.Find("input").InputAsync("sta");
        await cut.InvokeAsync(() => _time.Advance(Pause));
        await first;
        var second = cut.Find("input").InputAsync("status");

        // Act
        cut.Render(parameters => parameters.Add(x => x.Value, "sta"));

        // Assert
        cut.Find("input").GetAttribute("value").Should().Be("status");
        await cut.InvokeAsync(() => _time.Advance(Pause));
        await second;
        _handedOn.Should().Equal("sta", "status");
    }

    [Fact]
    public async Task Given_A_Value_Set_From_Outside_While_Typing_It_Shows_And_The_Typing_Is_Dropped()
    {
        // Arrange
        var cut = RenderField();
        var typing = cut.Find("input").InputAsync("sta");

        // Act
        cut.Render(parameters => parameters.Add(x => x.Value, "docs.example"));
        await cut.InvokeAsync(() => _time.Advance(Pause));
        await typing;

        // Assert
        cut.Find("input").GetAttribute("value").Should().Be("docs.example");
        _handedOn.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Text_Typed_Back_To_The_Value_Nothing_Is_Handed_On()
    {
        // Arrange
        var cut = RenderField("docs");

        // Act
        var first = cut.Find("input").InputAsync("doc");
        var second = cut.Find("input").InputAsync("docs");
        await cut.InvokeAsync(() => _time.Advance(Pause));
        await Task.WhenAll(first, second);

        // Assert
        _handedOn.Should().BeEmpty();
    }

    private IRenderedComponent<FilterInput> RenderField(string? value = null) =>
        Render<FilterInput>(parameters => parameters
            .Add(x => x.Value, value)
            .Add(x => x.ValueChanged, text => _handedOn.Add(text)));
}
