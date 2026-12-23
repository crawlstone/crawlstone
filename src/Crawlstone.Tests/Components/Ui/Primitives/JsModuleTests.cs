using Crawlstone.Components.Shell.Commands;
using Crawlstone.Components.Ui.DataDisplay;
using Crawlstone.Components.Ui.Overlays;
using Crawlstone.Components.Ui.Primitives;
using Crawlstone.Tests.Components.Ui.Primitives.Support;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Crawlstone.Tests.Components.Ui.Primitives;

public class JsModuleTests : UnitTestBase
{
    private const string Path = "./js/sample.js";

    [Fact]
    public async Task Given_Calls_While_The_Import_Is_Pending_They_Share_It()
    {
        // Arrange
        var browser = new HeldBrowser();
        await using var module = new JsModule(browser.Runtime, Path);
        var first = module.InvokeVoidAsync("one");
        var second = module.InvokeVoidAsync("two");

        // Act
        browser.CompleteImports();
        await Task.WhenAll(first, second);

        // Assert
        browser.Imports.Should().Be(1);
        browser.Module.Calls.Should().BeEquivalentTo("one", "two");
    }

    [Fact]
    public async Task Given_A_Circuit_Calls_That_Wait_For_The_Import_Run_In_The_Order_They_Were_Made()
    {
        // Arrange
        var circuit = Dispatcher.CreateDefault();
        var browser = new HeldBrowser();
        await using var module = new JsModule(browser.Runtime, Path);
        List<Task> calls = [];
        await circuit.InvokeAsync(() => calls.Add(module.InvokeVoidAsync("one")));
        await circuit.InvokeAsync(() => calls.Add(module.InvokeVoidAsync("two")));

        // Act
        browser.CompleteImports();
        await Task.WhenAll(calls);

        // Assert
        browser.Module.Calls.Should().Equal("one", "two");
    }

    [Fact]
    public async Task Given_Disposal_While_The_Import_Is_Pending_The_Module_Is_Released_And_Nothing_Runs()
    {
        // Arrange
        var browser = new HeldBrowser();
        var module = new JsModule(browser.Runtime, Path);
        var call = module.InvokeVoidAsync("one");
        var disposal = module.DisposeAsync();

        // Act
        browser.CompleteImports();
        await disposal;

        // Assert
        (await call).Should().BeFalse();
        browser.Module.Calls.Should().BeEmpty();
        browser.Module.IsDisposed.Should().BeTrue();
    }

    [Fact]
    public async Task Given_Disposal_Before_The_First_Call_Nothing_Is_Imported()
    {
        // Arrange
        var browser = new HeldBrowser();
        var module = new JsModule(browser.Runtime, Path);
        await module.DisposeAsync();

        // Act
        var voidCall = module.InvokeVoidAsync("one");
        var valueCall = module.InvokeAsync<string>("two");

        // Assert
        browser.Imports.Should().Be(0);
        (await voidCall).Should().BeFalse();
        (await valueCall).Ran.Should().BeFalse();
    }

    [Theory]
    [InlineData(typeof(JSException))]
    [InlineData(typeof(JSDisconnectedException))]
    [InlineData(typeof(TaskCanceledException))]
    public async Task Given_A_Browser_That_Cannot_Be_Reached_Calls_And_Disposal_Pass(Type failure)
    {
        // Arrange
        var browser = new HeldBrowser();
        var module = new JsModule(browser.Runtime, Path);
        browser.Module.Failure = failure == typeof(TaskCanceledException)
            ? new TaskCanceledException()
            : (Exception)Activator.CreateInstance(failure, "gone")!;

        var call = module.InvokeAsync<bool>("one");

        // Act
        browser.CompleteImports();
        var (ran, _) = await call;
        await module.DisposeAsync();

        // Assert
        ran.Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Failed_Import_The_Next_Call_Imports_Again()
    {
        // Arrange
        var browser = new HeldBrowser();
        await using var module = new JsModule(browser.Runtime, Path);
        var failed = module.InvokeVoidAsync("one");
        browser.FailImports(new JSException("offline"));
        await failed;

        var again = module.InvokeVoidAsync("one");

        // Act
        browser.CompleteImports();
        var ran = await again;

        // Assert
        browser.Imports.Should().Be(2);
        ran.Should().BeTrue();
    }

    [Theory]
    [InlineData("keys")]
    [InlineData("clipboard")]
    [InlineData("overlay")]
    public async Task Given_A_Widget_Module_Disposed_During_Its_Import_It_Is_Released(string widget)
    {
        // Arrange
        var browser = new HeldBrowser();
        var (module, call) = Start(widget, browser.Runtime);
        var disposal = module.DisposeAsync();

        // Act
        browser.CompleteImports();
        await call;
        await disposal;

        // Assert
        browser.Module.IsDisposed.Should().BeTrue();
    }

    [Fact]
    public async Task Given_Disposal_While_The_Key_Listener_Starts_It_Is_Stopped()
    {
        // Arrange
        var browser = new HeldBrowser();
        var listener = new FakeJsReference();
        var started = new TaskCompletionSource<object?>();
        browser.Module.Answer("start", started.Task);
        var keys = new CommandKeysModule(browser.Runtime);
        using var center = DotNetObjectReference.Create(new CommandCenter());
        var start = keys.StartAsync(center, ["j"]);
        browser.CompleteImports();
        var disposal = keys.DisposeAsync();

        // Act
        started.SetResult(listener.Reference);
        await start;
        await disposal;

        // Assert
        listener.Calls.Should().Equal("stop");
        listener.IsDisposed.Should().BeTrue();
        browser.Module.IsDisposed.Should().BeTrue();
    }

    private static (IAsyncDisposable Module, Task Call) Start(string widget, IJSRuntime js)
    {
        if (widget == "keys")
        {
            var keys = new PreventedKeys(js);
            return (keys, keys.SetAsync(new ElementReference(widget), ["Home"]));
        }

        if (widget == "clipboard")
        {
            var clipboard = new ClipboardModule(js);
            return (clipboard, clipboard.WriteTextAsync(widget));
        }

        var overlay = new OverlayModule(js);
        return (overlay, overlay.ShowPopoverAsync(new ElementReference(widget)));
    }
}
