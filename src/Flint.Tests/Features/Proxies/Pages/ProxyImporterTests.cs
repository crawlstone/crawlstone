using System.Text;
using Flint.Features.Proxies.Pages;
using Flint.Tests.Features.Proxies.Pages.Support;
using Microsoft.JSInterop;

namespace Flint.Tests.Features.Proxies.Pages;

public class ProxyImporterTests : ProxyPageTestBase
{
    [Fact]
    public async Task Given_Thousands_Of_Lines_With_Broken_Ones_The_Preview_Counts_And_Names_Them()
    {
        // Arrange
        var lines = Enumerable.Range(1, 3_000)
            .Select(number => number % 10 == 0 ? "broken secret-word" : $"p{number}.example:8080:anna:secret-word");
        var cut = RenderWith(string.Join('\n', lines));

        // Act
        await ClickAsync(cut, "Preview");

        // Assert
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("2,700 proxies will be added."), Timeouts.Render);
        cut.Markup.Should().Contain("300 lines can't be imported.");
        cut.Markup.Should().Contain("Line 10:");
        cut.Markup.Should().Contain("And 200 more.");
        cut.Markup.Should().NotContain("secret-word");
    }

    [Fact]
    public async Task Given_A_Preview_Import_Adds_The_List()
    {
        // Arrange
        var closed = false;
        var cut = RenderWith("one.example:8080\ntwo.example:8080", () => closed = true);
        await ClickAsync(cut, "Preview");
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("2 proxies will be added."), Timeouts.Render);

        // Act
        await ClickAsync(cut, "Import 2 proxies");

        // Assert
        Proxies.Imported!.Lines.Should().HaveCount(2);
        Proxies.Asked.Should().Equal($"import by {Member}");
        closed.Should().BeTrue();
    }

    [Fact]
    public async Task Given_An_Import_That_Succeeded_A_Second_Click_Imports_Nothing()
    {
        // Arrange
        var cut = RenderWith("one.example:8080");
        await ClickAsync(cut, "Preview");
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("1 proxy will be added."), Timeouts.Render);
        await ClickAsync(cut, "Import 1 proxy");

        // Act
        await ClickAsync(cut, "Import 1 proxy");

        // Assert
        Proxies.Asked.Should().Equal($"import by {Member}");
    }

    [Fact]
    public async Task Given_Nothing_Pasted_It_Asks_For_A_Line()
    {
        // Arrange
        var cut = RenderWith("  \n# only a comment");

        // Act
        await ClickAsync(cut, "Preview");

        // Assert
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("Paste at least one line."), Timeouts.Render);
    }

    [Fact]
    public async Task Given_Back_From_The_Preview_The_List_Takes_The_Focus()
    {
        // Arrange
        var cut = RenderWith("one.example:8080");
        await ClickAsync(cut, "Preview");
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("1 proxy will be added."), Timeouts.Render);

        // Act
        await ClickAsync(cut, "Back");

        // Assert
        var list = JSInterop.Invocations.Single(invocation => invocation.Identifier == "read").Arguments[0];
        JSInterop.VerifyFocusAsyncInvoke(calledTimes: 2)[1].Arguments[0].Should().Be(list);
    }

    private IRenderedComponent<ProxyImporter> RenderWith(string pasted, Action? closed = null)
    {
        JSInterop.SetupModule("./Features/Proxies/Pages/ProxyImporter.razor.js")
            .Setup<IJSStreamReference>("read", _ => true)
            .SetResult(new PastedText(pasted));

        return Render<ProxyImporter>(importer => importer
            .Add(sheet => sheet.Open, true)
            .Add(sheet => sheet.OnClose, () => closed?.Invoke()));
    }

    private static Task ClickAsync(IRenderedComponent<ProxyImporter> cut, string text) =>
        cut.FindAll("button").Single(button => button.TextContent.Trim() == text).ClickAsync();

    private sealed class PastedText(string text) : IJSStreamReference
    {
        private readonly byte[] _bytes = Encoding.UTF8.GetBytes(text);

        public long Length => _bytes.Length;

        public ValueTask<Stream> OpenReadStreamAsync(long maxAllowedSize, CancellationToken cancellationToken) =>
            ValueTask.FromResult<Stream>(new MemoryStream(_bytes));

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
