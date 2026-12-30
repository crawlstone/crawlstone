using System.Text;
using Crawlstone.Components.Playground;
using Crawlstone.Dashboard.Components.Playground;
using Crawlstone.Tests.Components.Playground.Support;
using Crawlstone.Ui.DataDisplay.Code;
using Crawlstone.Ui.Overlays.Toasts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace Crawlstone.Tests.Components.Playground;

public class CopyAndDownloadTests : PlaygroundPageTestBase
{
    private IReadOnlyList<string> Toasts =>
        [.. Services.GetRequiredService<ToastService>().Toasts.Select(toast => toast.Title)];

    private BunitJSModuleInterop AllowCopying(bool isAllowed)
    {
        var clipboard = JSInterop.SetupModule(ClipboardModule.ModulePath);
        clipboard.Setup<bool>("writeText", _ => true).SetResult(isAllowed);

        return clipboard;
    }

    private IRenderedComponent<PlaygroundPage> RenderRequest() =>
        RenderPage($"?url={Uri.EscapeDataString(Playground.Address)}");

    private static async Task CopyCodeAsync(IRenderedComponent<PlaygroundPage> cut, string language)
    {
        await cut.Button("Get code").ClickAsync();
        await cut.Button(language).ClickAsync();
        await cut.Find("dialog [aria-label=\"Copy code\"]").ClickAsync();
    }

    [Theory]
    [InlineData("cURL", "curl -X POST")]
    [InlineData("C#", "using System.Text;")]
    public async Task Given_A_Request_Its_Code_Is_Shown_And_Copied(string language, string start)
    {
        // Arrange
        var clipboard = AllowCopying(true);
        var cut = RenderRequest();

        // Act
        await CopyCodeAsync(cut, language);
        var copied = clipboard.Invocations["writeText"].Single().Arguments[0] as string;

        // Assert
        copied.Should().StartWith(start);
        copied.Should().Contain(Playground.Address);
        copied.Should().Contain("YOUR_API_KEY");
        cut.Find("dialog .code-block").TextContent.Should().Contain(start);
        cut.FindAll("dialog .code-token").Should().NotBeEmpty();
    }

    [Fact]
    public async Task Given_No_Address_There_Is_No_Code_And_The_Field_Says_Why()
    {
        // Arrange
        var cut = RenderPage();

        // Act
        await cut.Button("Get code").ClickAsync();

        // Assert
        cut.FindAll("dialog .code-block").Should().BeEmpty();
        cut.FindAll(".bar .form-field-error").Should().ContainSingle();
    }

    [Fact]
    public async Task Given_A_Browser_That_Refuses_The_Code_Stays_There_To_Select()
    {
        // Arrange
        AllowCopying(false);
        var cut = RenderRequest();

        // Act
        await CopyCodeAsync(cut, "cURL");

        // Assert
        cut.Find("dialog .code-block").TextContent.Should().Contain("curl -X POST");
        cut.Find("dialog .code-block-feedback").TextContent.Should().Contain("Select the code instead");
    }

    [Fact]
    public async Task Given_A_Result_All_Of_Its_Text_Is_Copied()
    {
        // Arrange
        var clipboard = AllowCopying(true);
        var result = Playground.Result with
        {
            Markdown = string.Concat(Enumerable.Repeat("Zeile\n", 50_000))
        };
        var cut = await ScrapeAsync(result);

        // Act
        await cut.Button("Copy").ClickAsync();

        // Assert
        clipboard.Invocations["writeText"].Single().Arguments[0].Should().Be(result.Markdown);
        Toasts.Should().Equal("Markdown copied");
    }

    [Fact]
    public async Task Given_A_Long_Result_All_Of_It_Is_Downloaded_Under_The_Hosts_Name()
    {
        // Arrange
        var html = new string('a', 1_500_000);
        var saved = "";
        var module = JSInterop.SetupModule(ResultText.ModulePath);
        module.SetupVoid("save", invocation => Read(invocation)).SetVoidResult();
        var result = Playground.Result with
        {
            Markdown = null,
            Html = html
        };
        var cut = await ScrapeAsync(result);

        // Act
        await cut.Button("Download").ClickAsync();

        // Assert
        saved.Should().Be(html);
        module.Invocations["save"].First().Arguments[0].Should().Be($"{new Uri(Playground.Address).Host.Replace('.', '-')}.html");

        bool Read(JSRuntimeInvocation invocation)
        {
            if (saved.Length > 0) return true;

            var stream = ((DotNetStreamReference)invocation.Arguments[1]!).Stream;
            using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
            saved = reader.ReadToEnd();

            return true;
        }
    }
}
