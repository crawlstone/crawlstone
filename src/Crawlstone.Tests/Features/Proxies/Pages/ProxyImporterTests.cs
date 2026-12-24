using System.Runtime.CompilerServices;
using System.Text;
using Crawlstone.Engine.Features.Proxies.Importing;
using Crawlstone.Features.Proxies.Pages;
using Crawlstone.Tests.Features.Proxies.Pages.Support;
using Microsoft.JSInterop;

namespace Crawlstone.Tests.Features.Proxies.Pages;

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

    [Fact]
    public async Task Given_A_Preview_Of_A_Closed_Sheet_The_Next_One_Starts_Empty()
    {
        // Arrange
        var answer = new TaskCompletionSource();
        Proxies.HeldAnswer = answer.Task;
        var cut = RenderWith("one.example:8080:anna:secret-word");
        var previewing = ClickAsync(cut, "Preview");
        await Proxies.Previewing.WaitAsync(Ct);
        await CloseAsync(cut);
        cut.Render(importer => importer.Add(sheet => sheet.Open, true));

        // Act
        answer.SetResult();
        await previewing.WaitAsync(Ct);

        // Assert
        cut.FindAll(".proxy-preview").Should().BeEmpty();
        cut.FindAll("dialog button").Select(button => button.TextContent.Trim()).Should().Contain("Preview");
        cut.Find(".proxy-import").HasAttribute("hidden").Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Preview_Still_Under_Way_When_The_Sheet_Closed_The_Next_One_Previews()
    {
        // Arrange
        Proxies.HeldAnswer = new TaskCompletionSource().Task;
        var cut = RenderWith("one.example:8080");
        _ = ClickAsync(cut, "Preview");
        await Proxies.Previewing.WaitAsync(Ct);
        await CloseAsync(cut);
        cut.Render(importer => importer.Add(sheet => sheet.Open, true));
        Proxies.HeldAnswer = null;

        // Act
        await ClickAsync(cut, "Preview");

        // Assert
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("1 proxy will be added."), Timeouts.Render);
    }

    [Fact]
    public async Task Given_A_Closed_Sheet_Nothing_Of_The_List_Is_Kept()
    {
        // Arrange
        var cut = RenderWith("one.example:8080:anna:secret-word");
        await ClickAsync(cut, "Preview");
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("1 proxy will be added."), Timeouts.Render);

        // Act
        await CloseAsync(cut);

        // Assert
        ListOf(cut.Instance).Should().BeNull();
        ImportOf(cut.Instance).Should().BeNull();
    }

    [Fact]
    public async Task Given_An_Import_That_Failed_After_The_Sheet_Closed_A_Toast_Says_So()
    {
        // Arrange
        var answer = new TaskCompletionSource();
        var cut = RenderWith("one.example:8080:anna:secret-word");
        await ClickAsync(cut, "Preview");
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("1 proxy will be added."), Timeouts.Render);
        Proxies.HeldAnswer = answer.Task;
        var importing = ClickAsync(cut, "Import 1 proxy");
        await CloseAsync(cut);
        cut.Render(importer => importer.Add(sheet => sheet.Open, true));

        // Act
        answer.SetException(new InvalidOperationException("secret-word"));
        await importing.WaitAsync(Ct);

        // Assert
        Toasts.Toasts.Select(toast => toast.Title).Should().Equal("The proxies weren't imported");
        cut.FindAll("[role=alert]").Should().BeEmpty();
        Logs.Text.Should().Contain(nameof(InvalidOperationException));
        Logs.Text.Should().NotContain("secret-word");
    }

    private static async Task CloseAsync(IRenderedComponent<ProxyImporter> cut)
    {
        cut.Render(importer => importer.Add(sheet => sheet.Open, false));
        await cut.Find("dialog").TriggerEventAsync("onclose", EventArgs.Empty);
    }

    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_parsed")]
    private static extern ref ProxyList? ListOf(ProxyImporter importer);

    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_import")]
    private static extern ref ProxyImport? ImportOf(ProxyImporter importer);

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
