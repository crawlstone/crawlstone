using Crawlstone.Components.Secrets;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Tests.Components.Secrets;

public class RenderWatchTests : ComponentTestBase
{
    private const string News = "news";

    private static readonly TimeSpan Reading = TimeSpan.FromSeconds(1);

    private readonly List<string> _shown = [];

    private RenderWatch<string> Watch => field ??= new(Services, _shown.Add);

    [Fact]
    public async Task Given_A_Circuit_The_Acknowledgement_Says_It_And_Nobody_Is_Asked()
    {
        // Arrange
        await OpenTheCircuitAsync();
        Watch.RenderBegins(News, isNews: true);
        var before = _shown.Count;

        // Act
        Watch.RenderShown();

        // Assert
        before.Should().Be(0);
        _shown.Should().Equal(News);
        JSInterop.Invocations.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_An_Earlier_Render_Acknowledged_The_Later_One_Is_Still_To_Come()
    {
        // Arrange
        await OpenTheCircuitAsync();
        Watch.RenderBegins("old", isNews: false);
        Watch.RenderBegins(News, isNews: true);

        // Act
        Watch.RenderShown();
        var before = _shown.Count;
        Watch.RenderShown();

        // Assert
        before.Should().Be(0);
        _shown.Should().Equal(News);
    }

    [Fact]
    public async Task Given_No_Circuit_The_Browser_Is_Asked()
    {
        // Arrange
        var told = new TaskCompletionSource<string>();
        var watch = new RenderWatch<string>(Services, told.SetResult);
        var answer = JSInterop.SetupVoid("Date.now");
        watch.RenderBegins(News, isNews: true);

        // Act
        watch.RenderShown();
        var before = told.Task.IsCompleted;
        answer.SetVoidResult();
        var shown = await told.Task.WaitAsync(Timeouts.Render, TimeProvider.System, Ct);

        // Assert
        before.Should().BeFalse();
        shown.Should().Be(News);
    }

    [Fact]
    public async Task Given_A_Time_To_Read_It_Is_Told_After_It_And_Newer_News_Takes_Its_Own()
    {
        // Arrange
        var time = new FakeTimeProvider();
        Services.AddSingleton<TimeProvider>(time);
        await OpenTheCircuitAsync();
        using var watch = new RenderWatch<string>(Services, _shown.Add, Reading);
        watch.RenderBegins(News, isNews: true);
        watch.RenderBegins("newer", isNews: true);
        watch.RenderShown();
        watch.RenderShown();

        // Act
        var atOnce = _shown.Count;
        time.Advance(Reading);
        var first = _shown.ToList();
        time.Advance(Reading);

        // Assert
        atOnce.Should().Be(0);
        first.Should().Equal(News);
        _shown.Should().Equal(News, "newer");
    }

    private async Task OpenTheCircuitAsync()
    {
        Services.AddSecrets();
        var line = Services.GetRequiredService<BrowserLine>();
        await line.OnCircuitOpenedAsync(null!, Ct);
    }
}
