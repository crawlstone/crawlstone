using Crawlstone.Dashboard.Browser;
using Crawlstone.Dashboard.Components.Layout;
using Crawlstone.Tests.Testing.Design.Primitives;
using Microsoft.JSInterop;

namespace Crawlstone.Tests.Common.Browser;

public class CommandKeysModuleTests : UnitTestBase
{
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
}
