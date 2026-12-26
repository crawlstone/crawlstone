using AngleSharp.Dom;
using Crawlstone.Components.Proxies;
using Crawlstone.Engine.Features.Proxies;
using Crawlstone.Engine.Features.Proxies.Health;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Tests.Components.Proxies.Support;
using Crawlstone.Tests.Testing;
using Crawlstone.Tests.Testing.Extensions;
using Crawlstone.Ui.Forms.Selects;
using Microsoft.AspNetCore.Components.Web;

namespace Crawlstone.Tests.Components.Proxies;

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
    public async Task Given_A_Wrong_Host_It_Shows_On_Submit_And_The_Engine_Is_Not_Asked()
    {
        // Arrange
        var cut = Render<ProxyEditor>(editor => editor.Add(sheet => sheet.Open, true));
        await TypeAsync(cut, "Host", "no host");
        await TypeAsync(cut, "Port", "8080");

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        cut.Markup.Should().Contain("The host must be a name or an IP address.");
        Proxies.Asked.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Wrong_Field_Its_Message_Goes_Once_It_Is_Corrected()
    {
        // Arrange
        var cut = Render<ProxyEditor>(editor => editor.Add(sheet => sheet.Open, true));
        await cut.Find("form").SubmitAsync();

        // Act
        await TypeAsync(cut, "Host", "proxy.example");

        // Assert
        InvalidFields(cut).Should().Equal("Port");
    }

    [Fact]
    public async Task Given_A_Password_Without_A_User_The_Engine_Says_So_At_The_User()
    {
        // Arrange
        var cut = Render<ProxyEditor>(editor => editor.Add(sheet => sheet.Open, true));
        await TypeAsync(cut, "Host", "proxy.example");
        await TypeAsync(cut, "Port", "8080");
        await TypeAsync(cut, "Password", "word");

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        cut.Markup.Should().Contain("A password needs a user.");
        InvalidFields(cut).Should().Equal("User");
    }

    [Fact]
    public async Task Given_A_Refusal_Of_A_Field_The_Form_Lacks_It_Is_Still_Told()
    {
        // Arrange
        var cut = RenderOf(Proxy(1));
        var details = new Dictionary<string, string[]>
        {
            ["proxies"] = ["There are too many."]
        };
        var refusal = new CrawlstoneError(ErrorCode.InvalidRequest, "There are too many.")
        {
            Details = details
        };
        Proxies.Failure = new CrawlstoneException(refusal);

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        cut.Find("[role=alert]").TextContent.Should().Contain("The proxy wasn't saved. There are too many.");
    }

    [Fact]
    public async Task Given_A_Sheet_Opened_Again_No_Old_Message_Is_Left()
    {
        // Arrange
        var cut = Render<ProxyEditor>(editor => editor.Add(sheet => sheet.Open, true));
        await cut.Find("form").SubmitAsync();
        cut.Render(editor => editor.Add(sheet => sheet.Open, false));

        // Act
        cut.Render(editor => editor.Add(sheet => sheet.Open, true).Add(sheet => sheet.Proxy, Proxy(1)));

        // Assert
        InvalidFields(cut).Should().BeEmpty();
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
        cut.Render(editor => editor.Add(sheet => sheet.Proxy, Elsewhere("other.example")));

        // Assert
        InputOf(cut, "Host").GetAttribute("value").Should().Be("typed.example");
        cut.Find("[role=alert]").TextContent.Should().ContainAll("Your input is kept.", "Host: other.example");
    }

    [Fact]
    public async Task Given_A_Change_By_Somebody_Else_The_First_Submit_Asks_For_Nothing_And_Shows_It()
    {
        // Arrange
        var cut = RenderOf(Proxy(1));
        cut.Render(editor => editor.Add(sheet => sheet.Proxy, Elsewhere("other.example")));

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        Proxies.Asked.Should().BeEmpty();
        JSInterop.FocusedReferenceId.Should().NotBeNullOrEmpty();
        SaveButton(cut).Should().Be("Save over it");
    }

    [Fact]
    public async Task Given_A_Change_That_Was_Shown_The_Second_Submit_Saves_What_Was_Entered_Over_It()
    {
        // Arrange
        var cut = RenderOf(Proxy(1));
        await TypeAsync(cut, "Host", "typed.example");
        cut.Render(editor => editor.Add(sheet => sheet.Proxy, Elsewhere("other.example")));
        await cut.Find("form").SubmitAsync();

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        Proxies.Saved.Select(saved => saved.Host).Should().Equal("typed.example");
    }

    [Fact]
    public async Task Given_Fields_Nobody_Touched_Here_Saving_Over_A_Change_Keeps_Theirs()
    {
        // Arrange
        var state = Proxy(1);
        var theirs = state with { Proxy = state.Proxy with { User = "bert", Country = "DE" } };
        var cut = RenderOf(state);
        await TypeAsync(cut, "Name", "Mine");
        cut.Render(editor => editor.Add(sheet => sheet.Proxy, theirs));
        await cut.Find("form").SubmitAsync();

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        Proxies.Saved.Should().ContainSingle();
        Proxies.Saved[0].User.Should().Be("bert");
        Proxies.Saved[0].Label.Should().Be("Mine");
        Proxies.Saved[0].Country.Should().Be("DE");
    }

    [Fact]
    public async Task Given_A_Warning_The_Browser_Has_Not_Shown_A_Second_Submit_Saves_Nothing()
    {
        // Arrange
        JSInterop.SetupVoid("Blazor._internal.domWrapper.focus", _ => true);
        var cut = RenderOf(Proxy(1));
        cut.Render(editor => editor.Add(sheet => sheet.Proxy, Elsewhere("other.example")));
        await cut.Find("form").SubmitAsync();

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        Proxies.Asked.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_Another_Change_After_The_Warning_It_Is_Shown_First_As_Well()
    {
        // Arrange
        var cut = RenderOf(Proxy(1));
        cut.Render(editor => editor.Add(sheet => sheet.Proxy, Elsewhere("other.example")));
        await cut.Find("form").SubmitAsync();
        cut.Render(editor => editor.Add(sheet => sheet.Proxy, Elsewhere("third.example")));

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        Proxies.Asked.Should().BeEmpty();
        cut.Find("[role=alert]").TextContent.Should().Contain("Host: third.example");
    }

    [Fact]
    public async Task Given_A_Second_Warning_The_Browser_Has_Not_Shown_Nothing_Is_Saved()
    {
        // Arrange
        var cut = RenderOf(Proxy(1));
        cut.Render(editor => editor.Add(sheet => sheet.Proxy, Elsewhere("other.example")));
        await cut.Find("form").SubmitAsync();
        JSInterop.SetupVoid("Blazor._internal.domWrapper.focus", _ => true);
        cut.Render(editor => editor.Add(sheet => sheet.Proxy, Elsewhere("third.example")));
        await cut.Find("form").SubmitAsync();

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        Proxies.Asked.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Change_Taken_Back_Before_Any_Press_The_Next_One_Saves()
    {
        // Arrange
        var cut = RenderOf(Proxy(1));
        cut.Render(editor => editor.Add(sheet => sheet.Proxy, Elsewhere("other.example")));
        cut.Render(editor => editor.Add(sheet => sheet.Proxy, Proxy(1)));
        var notices = cut.FindAll("[role=alert]").Count;

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        notices.Should().Be(0);
        Proxies.Saved.Should().ContainSingle();
    }

    [Fact]
    public void Given_Another_Proxy_While_Open_The_Form_Is_Its_Own()
    {
        // Arrange
        var cut = Render<ProxyEditor>(editor => editor.Add(sheet => sheet.Open, true));

        // Act
        cut.Render(editor => editor.Add(sheet => sheet.Proxy, Proxy(1)));
        cut.Render(editor => editor.Add(sheet => sheet.Proxy, Elsewhere("other.example")));

        // Assert
        InputOf(cut, "Host").GetAttribute("value").Should().Be("proxy1.example");
        cut.Find("[role=alert]").TextContent.Should().Contain("Host: other.example");
    }

    [Fact]
    public async Task Given_A_Refused_Save_And_A_Newer_List_The_Newest_Change_Is_Shown()
    {
        // Arrange
        Proxies.Theirs = Elsewhere("other.example").Proxy;
        var cut = RenderOf(Proxy(1));
        cut.Render(editor => editor.Add(
            sheet => sheet.OnSaved,
            () => cut.Render(again => again.Add(sheet => sheet.Proxy, Elsewhere("third.example")))));

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        cut.Find("[role=alert]").TextContent.Should().Contain("Host: third.example");
    }

    [Fact]
    public async Task Given_A_Refused_Save_After_The_Sheet_Closed_A_Toast_Says_So()
    {
        // Arrange
        var answer = new TaskCompletionSource();
        Proxies.HeldAnswer = answer.Task;
        Proxies.Theirs = Elsewhere("other.example").Proxy;
        var cut = RenderOf(Proxy(1));
        var submitted = cut.Find("form").SubmitAsync();
        cut.Render(editor => editor.Add(sheet => sheet.Open, false));

        // Act
        answer.SetResult();
        await submitted.WaitAsync(Ct);

        // Assert
        Toasts.Toasts.Select(toast => toast.Description).Should().Equal("Proxy 1: Somebody else changed it meanwhile.");
    }

    [Fact]
    public async Task Given_The_Second_Click_Of_A_Double_Click_On_Save_It_Does_Not_Save_Over_A_Change()
    {
        // Arrange
        var cut = RenderOf(Proxy(1));
        cut.Render(editor => editor.Add(sheet => sheet.Proxy, Elsewhere("other.example")));
        await cut.Find("form").SubmitAsync();
        await cut.Find("dialog button[type=submit]").ClickAsync(new MouseEventArgs { Detail = 2 });

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        Proxies.Asked.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Save_That_Crossed_A_Change_The_Input_Is_Kept_And_The_Next_One_Goes_Over_It()
    {
        // Arrange
        Proxies.Theirs = Elsewhere("other.example").Proxy;
        var cut = RenderOf(Proxy(1));
        await TypeAsync(cut, "Host", "typed.example");
        await cut.Find("form").SubmitAsync();
        var told = cut.Find("[role=alert]").TextContent;
        var saved = Proxies.Saved.Count;

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        saved.Should().Be(0);
        told.Should().ContainAll("Your input is kept.", "Host: other.example");
        Proxies.Saved.Select(details => details.Host).Should().Equal("typed.example");
    }

    [Fact]
    public async Task Given_A_Change_That_Was_Taken_Back_Unseen_It_Is_Shown_Before_Anything_Is_Saved()
    {
        // Arrange
        var cut = RenderOf(Proxy(1));
        cut.Render(editor => editor.Add(sheet => sheet.Proxy, Elsewhere("other.example")));
        await cut.Find("form").SubmitAsync();
        Proxies.Theirs = Proxy(1).Proxy;

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        Proxies.Saved.Should().BeEmpty();
        InputOf(cut, "Host").GetAttribute("value").Should().Be("proxy1.example");
        cut.Find("[role=alert]").TextContent.Should().Contain("Host: proxy1.example");
    }

    [Fact]
    public async Task Given_The_News_Of_The_Own_Save_Before_Its_Answer_It_Is_No_Change_By_Somebody_Else()
    {
        // Arrange
        var cut = RenderOf(Proxy(1));
        Proxies.HeldAnswer = new TaskCompletionSource().Task;
        _ = cut.Find("form").SubmitAsync();

        // Act
        cut.Render(editor => editor.Add(sheet => sheet.Proxy, Elsewhere("own.example")));

        // Assert
        Proxies.Asked.Should().ContainSingle();
        cut.FindAll("[role=alert]").Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Save_Still_Under_Way_When_The_Sheet_Closed_The_Next_One_Saves()
    {
        // Arrange
        Proxies.HeldAnswer = new TaskCompletionSource().Task;
        var cut = RenderOf(Proxy(1));
        _ = cut.Find("form").SubmitAsync();
        cut.Render(editor => editor.Add(sheet => sheet.Open, false));
        cut.Render(editor => editor.Add(sheet => sheet.Open, true).Add(sheet => sheet.Proxy, Proxy(2)));
        Proxies.HeldAnswer = null;

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        Proxies.Saved.Select(saved => saved.Host).Should().Equal("proxy2.example");
    }

    [Fact]
    public async Task Given_A_Save_Over_It_That_Fails_The_Change_Stays_On_Screen()
    {
        // Arrange
        var cut = RenderOf(Proxy(1));
        cut.Render(editor => editor.Add(sheet => sheet.Proxy, Elsewhere("other.example")));
        await cut.Find("form").SubmitAsync();
        Proxies.Failure = new InvalidOperationException("secret-word");

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        SaveButton(cut).Should().Be("Save over it");
        cut.Find("[role=alert]").TextContent.Should().ContainAll("The proxy wasn't saved.", "Host: other.example");
        cut.Markup.Should().NotContain("secret-word");
    }

    [Fact]
    public void Given_A_Password_Changed_By_Somebody_Else_It_Says_Only_That()
    {
        // Arrange
        const string other = "CfDJ8-another-ciphertext";
        var state = Proxy(1);
        var cut = RenderOf(state);

        // Act
        cut.Render(editor => editor.Add(
            sheet => sheet.Proxy, state with { Proxy = state.Proxy with { PasswordProtected = other } }));

        // Assert
        cut.Find("[role=alert]").TextContent.Should().Contain("The password was changed.");
        cut.Markup.Should().NotContainAny(Ciphertext, other);
    }

    [Fact]
    public void Given_A_Test_Result_Or_A_Switch_While_Open_It_Is_No_Change()
    {
        // Arrange
        var cut = RenderOf(Proxy(1));

        // Act
        cut.Render(editor => editor.Add(
            sheet => sheet.Proxy, Proxy(1, new ProxyHealth(Guid.Empty), isEnabled: false)));

        // Assert
        cut.FindAll("[role=alert]").Should().BeEmpty();
    }

    [Fact]
    public async Task Given_An_Unexpected_Failure_After_The_Sheet_Closed_A_Toast_Says_So()
    {
        // Arrange
        var answer = new TaskCompletionSource();
        var cut = RenderOf(Proxy(1));
        Proxies.HeldAnswer = answer.Task;
        var submitted = cut.Find("form").SubmitAsync();
        cut.Render(editor => editor.Add(sheet => sheet.Open, false));

        // Act
        answer.SetException(new InvalidOperationException("secret-word"));
        await submitted.WaitAsync(Ct);

        // Assert
        Toasts.Toasts.Select(toast => toast.Title).Should().Equal("The proxy wasn't saved");
        Toasts.Toasts[0].Description.Should().Be("Proxy 1: Try again in a moment.");
        Logs.Text.Should().Contain(nameof(InvalidOperationException));
        Logs.Text.Should().NotContain("secret-word");
    }

    [Theory]
    [InlineData("8080", "Host")]
    [InlineData("none", "Port")]
    public async Task Given_A_Refused_Submit_The_First_Wrong_Field_Takes_The_Focus(string port, string field)
    {
        // Arrange
        var cut = Render<ProxyEditor>(editor => editor.Add(sheet => sheet.Open, true));
        await TypeAsync(cut, "Port", port);
        if (field == "Port") await TypeAsync(cut, "Host", "proxy.example");

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        await cut.WaitForAssertionAsync(() => JSInterop.VerifyInvoke("focusInvalid"), Timeouts.Render);
        InvalidFields(cut).First().Should().Be(field);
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

        Proxies.Failure = new CrawlstoneException(new CrawlstoneError(ErrorCode.NotFound, "There is no such proxy."));

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        cut.Find("[role=alert]").TextContent.Should().Contain("This proxy was removed");
        JSInterop.VerifyFocusAsyncInvoke();
        cut.FindAll("dialog button[type=submit]").Should().BeEmpty();
        reloaded.Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_Save_That_Succeeded_A_Second_Submit_Sends_Nothing()
    {
        // Arrange
        var cut = Render<ProxyEditor>(editor => editor.Add(sheet => sheet.Open, true));
        await TypeAsync(cut, "Host", "proxy.example");
        await TypeAsync(cut, "Port", "8080");
        await cut.Find("form").SubmitAsync();

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        Proxies.Saved.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_A_Refusal_That_Arrives_After_The_Sheet_Closed_Nothing_Takes_The_Focus()
    {
        // Arrange
        var answer = new TaskCompletionSource();
        var cut = Render<ProxyEditor>(editor => editor.Add(sheet => sheet.Open, true));
        await TypeAsync(cut, "Host", "proxy.example");
        await TypeAsync(cut, "Port", "8080");
        await TypeAsync(cut, "Password", "word");
        Proxies.Held = answer.Task;
        var submitted = cut.Find("form").SubmitAsync();
        cut.Render(editor => editor.Add(sheet => sheet.Open, false));

        // Act
        answer.SetResult();
        await submitted.WaitAsync(Ct);

        // Assert
        JSInterop.Invocations.Should().NotContain(call => call.Identifier.Contains("focus"));
    }

    [Fact]
    public async Task Given_The_Second_Click_Of_A_Double_Click_On_Test_It_Is_Not_Asked_Again()
    {
        // Arrange
        var tested = 0;
        var cut = Render<ProxyEditor>(editor => editor
            .Add(sheet => sheet.Open, true)
            .Add(sheet => sheet.Proxy, Proxy(1))
            .Add(sheet => sheet.OnTest, _ => tested++));
        var test = cut.FindAll("dialog button").Single(button => button.TextContent.Trim() == "Test");
        await test.ClickAsync(new MouseEventArgs { Detail = 1 });

        // Act
        await test.ClickAsync(new MouseEventArgs { Detail = 2 });

        // Assert
        tested.Should().Be(1);
    }

    // By their labels, in the order of the form, the first of which takes the focus
    private static IEnumerable<string> InvalidFields(IRenderedComponent<ProxyEditor> cut) =>
        cut.FindAll(".form-field:has([aria-invalid=true]) .form-field-label")
            .Select(label => label.TextContent.Trim().TrimEnd('*').Trim());

    private IRenderedComponent<ProxyEditor> RenderOf(ProxyState proxy) =>
        Render<ProxyEditor>(editor => editor
            .Add(sheet => sheet.Open, true)
            .Add(sheet => sheet.Proxy, proxy));

    // The first proxy as somebody else changed it meanwhile
    private static ProxyState Elsewhere(string host)
    {
        var state = Proxy(1);

        return state with
        {
            Proxy = state.Proxy with
            {
                Host = host
            }
        };
    }

    private static string SaveButton(IRenderedComponent<ProxyEditor> cut) =>
        cut.Find("dialog button[type=submit]").TextContent.Trim();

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
