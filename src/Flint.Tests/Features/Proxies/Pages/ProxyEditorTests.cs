using AngleSharp.Dom;
using Flint.Components.Ui.Forms;
using Flint.Features.Proxies;
using Flint.Features.Proxies.Pages;
using Flint.Infrastructure.Errors;
using Flint.Tests.Features.Proxies.Pages.Support;

namespace Flint.Tests.Features.Proxies.Pages;

public class ProxyEditorTests : ProxyPageTestBase
{
    [Fact]
    public async Task Given_A_New_Proxy_It_Is_Added_With_What_Was_Entered()
    {
        // Arrange
        var closed = false;
        var cut = Render<ProxyEditor>(editor => editor
            .Add(sheet => sheet.Open, true)
            .Add(sheet => sheet.OnClose, () => closed = true));

        await TypeAsync(cut, "Host", "proxy.example");
        await TypeAsync(cut, "Port", "8080");

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        Proxies.Saved.Should().Equal(new ProxyDetails(ProxyScheme.Http, "proxy.example", 8080));
        closed.Should().BeTrue();
    }

    [Fact]
    public async Task Given_Wrong_Fields_Each_Says_What_Is_Wrong()
    {
        // Arrange
        var cut = Render<ProxyEditor>(editor => editor.Add(sheet => sheet.Open, true));
        await TypeAsync(cut, "Port", "none");

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        cut.Markup.Should().Contain("The host must be a name or an IP address.");
        cut.Markup.Should().Contain("The port must be between 1 and 65535.");
    }

    [Fact]
    public void Given_A_Proxy_Its_Fields_Are_Filled_And_Its_Password_Is_Not()
    {
        // Act
        var cut = Render<ProxyEditor>(editor => editor
            .Add(sheet => sheet.Open, true)
            .Add(sheet => sheet.Proxy, Proxy(1)));

        // Assert
        cut.Find("input[type=password]").GetAttribute("value").Should().BeNullOrEmpty();
        cut.Markup.Should().NotContain(Ciphertext);
        cut.Markup.Should().Contain("Leave empty to keep the password.");
    }

    [Fact]
    public async Task Given_A_Change_That_Arrives_While_Open_What_Was_Typed_Stays()
    {
        // Arrange
        var cut = Render<ProxyEditor>(editor => editor
            .Add(sheet => sheet.Open, true)
            .Add(sheet => sheet.Proxy, Proxy(1)));

        await TypeAsync(cut, "Host", "typed.example");

        // Act
        cut.Render(editor => editor.Add(sheet => sheet.Proxy, Proxy(2)));
        await cut.Find("form").SubmitAsync();

        // Assert
        Proxies.Saved.Select(saved => saved.Host).Should().Equal("typed.example");
    }

    [Theory]
    [InlineData("8080", "Host")]
    [InlineData("none", "Port")]
    public async Task Given_A_Refused_Save_The_First_Wrong_Field_Takes_The_Focus(string port, string field)
    {
        // Arrange
        var cut = Render<ProxyEditor>(editor => editor.Add(sheet => sheet.Open, true));
        await TypeAsync(cut, "Port", port);
        if (field == "Port") await TypeAsync(cut, "Host", "proxy.example");

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        var focused = JSInterop.VerifyFocusAsyncInvoke().Arguments[0];
        var expected = cut.FindComponents<Input>().Single(input => input.Find("input").Id == InputOf(cut, field).Id);
        await cut.InvokeAsync(() => expected.Instance.FocusAsync().AsTask());

        JSInterop.VerifyFocusAsyncInvoke(calledTimes: 2)[1].Arguments[0].Should().Be(focused);
    }

    [Fact]
    public void Given_A_Removed_Proxy_It_Says_So_And_Offers_Neither_Test_Nor_Save()
    {
        // Act
        var cut = Render<ProxyEditor>(editor => editor
            .Add(sheet => sheet.Open, true)
            .Add(sheet => sheet.Proxy, Proxy(1))
            .Add(sheet => sheet.IsRemoved, true));

        // Assert
        cut.Find("[role=alert]").TextContent.Should().Contain("This proxy was removed");
        cut.FindAll("dialog button").Select(button => button.TextContent.Trim())
            .Should().NotContain(["Test", "Save"]);
    }

    [Fact]
    public async Task Given_A_Save_That_Finds_The_Proxy_Gone_It_Says_So_Where_The_Focus_Goes()
    {
        // Arrange
        var reloaded = false;
        var cut = Render<ProxyEditor>(editor => editor
            .Add(sheet => sheet.Open, true)
            .Add(sheet => sheet.Proxy, Proxy(1))
            .Add(sheet => sheet.OnSaved, () => reloaded = true));

        Proxies.Failure = new FlintException(new FlintError(ErrorCode.NotFound, "There is no such proxy."));

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        cut.Find("[role=alert]").TextContent.Should().Contain("This proxy was removed");
        JSInterop.VerifyFocusAsyncInvoke();
        cut.FindAll("dialog button[type=submit]").Should().BeEmpty();
        reloaded.Should().BeTrue();
    }

    private static IElement InputOf(IRenderedComponent<ProxyEditor> cut, string label)
    {
        var id = cut.FindAll("label").Single(found => found.TextContent.Trim().TrimEnd('*').Trim() == label)
            .GetAttribute("for");

        return cut.Find($"#{id}");
    }

    private static async Task TypeAsync(IRenderedComponent<ProxyEditor> cut, string label, string value)
    {
        var id = cut.FindAll("label").Single(found => found.TextContent.Trim().TrimEnd('*').Trim() == label)
            .GetAttribute("for");

        await cut.Find($"#{id}").InputAsync(value);
    }
}
