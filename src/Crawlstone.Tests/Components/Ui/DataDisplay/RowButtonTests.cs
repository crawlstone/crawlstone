using Crawlstone.Components.Ui.DataDisplay;
using Crawlstone.Tests.Components.Ui.DataDisplay.Support;

namespace Crawlstone.Tests.Components.Ui.DataDisplay;

public class RowButtonTests : DataDisplayTestBase
{
    [Fact]
    public void Renders_A_Button_The_Arrow_Keys_Of_A_Table_Find()
    {
        // Act
        var cut = Render<RowButton>(parameters => parameters
            .Add(row => row.Class, "request-open")
            .AddUnmatched("title", "https://shop.example/")
            .AddChildContent("shop.example"));

        // Assert
        cut.Find("button").GetAttribute("type").Should().Be("button");
        cut.Find("button").HasAttribute("data-row-action").Should().BeTrue();
        cut.Find("button").ClassName.Should().Be("row-button request-open");
        cut.Find("button").GetAttribute("title").Should().Be("https://shop.example/");
        cut.Find("button").TextContent.Trim().Should().Be("shop.example");
    }

    [Fact]
    public async Task Given_A_Row_That_Opens_A_Second_Click_Does_Nothing()
    {
        // Arrange
        var opened = 0;
        var work = new TaskCompletionSource();
        var cut = Render<RowButton>(parameters => parameters.Add(row => row.OnClick, () =>
        {
            opened++;
            return work.Task;
        }));

        var first = cut.Find("button").ClickAsync();

        // Act
        var second = cut.Find("button").ClickAsync();

        // Assert
        opened.Should().Be(1);
        await cut.InvokeAsync(work.SetResult);
        await Task.WhenAll(first, second);
    }
}
