using Crawlstone.Ui.Forms.Filters;
using Crawlstone.Ui.Forms.TextInputs;
using Crawlstone.Ui.Tests.Forms.Support;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Ui.Tests.Forms.Filters;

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

    [Fact]
    public async Task Given_The_Field_Is_Left_Before_The_Typing_Paused_The_Text_Is_Handed_On_At_Once_And_Once()
    {
        // Arrange
        var cut = RenderField();
        var typing = cut.Find("input").InputAsync("sta");

        // Act
        await cut.Find("input").FocusOutAsync();
        var handedOnLeaving = _handedOn.ToList();
        await cut.InvokeAsync(() => _time.Advance(Pause));
        await typing;

        // Assert
        handedOnLeaving.Should().Equal("sta");
        _handedOn.Should().Equal("sta");
    }

    [Fact]
    public async Task Given_The_Field_Is_Left_Without_New_Typing_Nothing_Is_Handed_On()
    {
        // Arrange
        var cut = RenderField("docs");

        // Act
        await cut.Find("input").FocusOutAsync();

        // Assert
        _handedOn.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Clear_Right_After_Typing_The_Field_Empties_And_The_Text_Never_Comes_Back()
    {
        // Arrange
        var cut = RenderField();
        var typing = cut.Find("input").InputAsync("sta");
        await cut.Find("input").FocusOutAsync();
        cut.Render(parameters => parameters.Add(x => x.Value, "sta"));

        // Act
        cut.Render(parameters => parameters.Add(x => x.Value, null));
        await cut.InvokeAsync(() => _time.Advance(Pause));
        await typing;

        // Assert
        cut.Find("input").GetAttribute("value").Should().BeNullOrEmpty();
        _handedOn.Should().Equal("sta");
    }

    [Fact]
    public async Task Given_A_Clear_That_Arrives_After_Newer_Typing_The_Typing_Stays()
    {
        // Arrange
        var cut = RenderField("sta");
        var typing = cut.Find("input").InputAsync("docs");

        // Act
        cut.Render(parameters => parameters.Add(x => x.Value, null));
        await cut.InvokeAsync(() => _time.Advance(Pause));
        await typing;

        // Assert
        cut.Find("input").GetAttribute("value").Should().Be("docs");
        _handedOn.Should().Equal("docs");
    }

    [Fact]
    public async Task Given_A_Clear_That_Arrives_After_Newer_Text_Was_Handed_On_The_Text_Stays()
    {
        // Arrange
        var cut = RenderField("sta");
        var typing = cut.Find("input").InputAsync("docs");
        await cut.Find("input").FocusOutAsync();
        await typing;

        // Act
        cut.Render(parameters => parameters.Add(x => x.Value, null));

        // Assert
        cut.Find("input").GetAttribute("value").Should().Be("docs");
    }

    [Fact]
    public async Task Given_A_Field_Emptied_At_The_Press_The_Clear_Does_Not_Write_It_Again()
    {
        // Arrange
        var cut = RenderField("sta");
        _ = cut.Find("input").InputAsync("");
        await cut.InvokeAsync(() => _time.Advance(Pause));

        // Act
        cut.Render(parameters => parameters.Add(x => x.Value, null));

        // Assert
        cut.FindComponent<Input>().Instance.Value.Should().Be("");
    }

    [Fact]
    public async Task Given_A_Filter_That_Was_Given_Up_The_Field_Shows_Its_Value_And_Takes_The_Same_Text_Again()
    {
        // Arrange
        var cut = Render<FilterInput>(parameters => parameters
            .Add(x => x.Value, "docs")
            .Add(x => x.Filter, text =>
            {
                _handedOn.Add(text);
                return Task.FromResult(false);
            }));
        await TypeAndLeaveAsync(cut);
        var shown = cut.Find("input").GetAttribute("value");

        // Act
        await TypeAndLeaveAsync(cut);

        // Assert
        shown.Should().Be("docs");
        _handedOn.Should().Equal("retry", "retry");
    }

    [Fact]
    public async Task Given_Newer_Typing_When_A_Filter_Is_Given_Up_The_Typing_Stays()
    {
        // Arrange
        var isMade = new TaskCompletionSource<bool>();
        var cut = Render<FilterInput>(parameters => parameters.Add(x => x.Filter, _ => isMade.Task));
        _ = cut.Find("input").InputAsync("retry");
        var left = cut.Find("input").FocusOutAsync();
        _ = cut.Find("input").InputAsync("retry after");

        // Act
        isMade.SetResult(false);
        await left;

        // Assert
        cut.Find("input").GetAttribute("value").Should().Be("retry after");
    }

    private static async Task TypeAndLeaveAsync(IRenderedComponent<FilterInput> cut)
    {
        var typing = cut.Find("input").InputAsync("retry");
        await cut.Find("input").FocusOutAsync();
        await typing;
    }

    private IRenderedComponent<FilterInput> RenderField(string? value = null) =>
        Render<FilterInput>(parameters => parameters
            .Add(x => x.Value, value)
            .Add(x => x.ValueChanged, text => _handedOn.Add(text)));
}
