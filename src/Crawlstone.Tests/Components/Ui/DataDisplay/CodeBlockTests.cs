using Microsoft.JSInterop;
using Crawlstone.Components.Ui.DataDisplay;
using Crawlstone.Tests.Components.Ui.DataDisplay.Support;

namespace Crawlstone.Tests.Components.Ui.DataDisplay;

public class CodeBlockTests : DataDisplayTestBase
{
    [Fact]
    public void Renders_Each_Line_Of_The_Code_With_Its_Number()
    {
        // Act
        var cut = RenderCode();

        // Assert
        cut.CodeLines().Should().Equal(DataDisplay.CodeLinesInOrder);
        cut.LineNumbers().Should().Equal("1", "2", "3");
    }

    [Fact]
    public void Given_A_Final_Line_Break_It_Shows_No_Empty_Line_After_The_Code()
    {
        // Act
        var cut = Render<CodeBlock>(parameters => parameters.Add(code => code.Code, $"{DataDisplay.Code}\n"));

        // Assert
        cut.CodeLines().Should().Equal(DataDisplay.CodeLinesInOrder);
    }

    [Fact]
    public void Given_Line_Numbers_Off_No_Line_Carries_A_Number()
    {
        // Act
        var cut = Render<CodeBlock>(parameters => parameters
            .Add(code => code.Code, DataDisplay.Code)
            .Add(code => code.LineNumbers, false));

        // Assert
        cut.FindAll(".code-block-line").Should().HaveCount(DataDisplay.CodeLinesInOrder.Count);
        cut.FindAll(".code-block-line[data-line-number]").Should().BeEmpty();
    }

    [Fact]
    public void Given_A_Language_It_Shows_It_Above_The_Code()
    {
        // Act
        var cut = Render<CodeBlock>(parameters => parameters
            .Add(code => code.Code, DataDisplay.Code)
            .Add(code => code.Language, DataDisplay.Language));

        // Assert
        cut.Find(".code-block-header .code-block-language").TextContent.Should().Be(DataDisplay.Language);
    }

    [Fact]
    public void Given_No_Language_It_Shows_No_Header_And_Its_Copy_Button_Stands_Beside_The_Code()
    {
        // Act
        var cut = RenderCode();

        // Assert
        cut.FindAll(".code-block-header").Should().BeEmpty();

        cut
            .Find(".code-block > .code-block-actions button")
            .GetAttribute("aria-label")
            .Should()
            .Be("Copy code");
    }

    [Fact]
    public void Given_Wrapping_Its_Lines_Break_Instead_Of_Scrolling()
    {
        // Act
        var cut = Render<CodeBlock>(parameters => parameters
            .Add(block => block.Code, DataDisplay.Code)
            .Add(block => block.Wrap, true));

        // Assert
        cut.Find(".code-block").GetAttribute("data-wrap").Should().Be("true");
    }

    [Fact]
    public void Given_A_Language_Its_Copy_Button_Sits_In_The_Header()
    {
        // Act
        var cut = Render<CodeBlock>(parameters => parameters
            .Add(code => code.Code, DataDisplay.Code)
            .Add(code => code.Language, DataDisplay.Language));

        // Assert
        cut
            .Find(".code-block-header .code-block-actions button")
            .GetAttribute("aria-label")
            .Should()
            .Be("Copy code");
    }

    [Fact]
    public void Keeps_The_Code_Focusable_So_A_Keyboard_Scrolls_A_Wide_Line()
    {
        // Act
        var cut = RenderCode();

        // Assert
        cut.Find("pre").GetAttribute("tabindex").Should().Be("0");
    }

    [Fact]
    public void Shows_A_Copy_Icon_And_An_Empty_Status_Before_A_Copy()
    {
        // Act
        var cut = RenderCode();

        // Assert
        cut.CopyIcon().Should().Be("copy");
        cut.Find(".code-block-feedback").GetAttribute("role").Should().Be("status");
        cut.Find(".code-block-feedback").TextContent.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Copy_It_Writes_The_Code_To_The_Clipboard()
    {
        // Arrange
        Clipboard.Setup<bool>("writeText", DataDisplay.Code).SetResult(true);
        var cut = RenderCode();

        // Act
        await cut.CopyAsync();

        // Assert
        Clipboard.VerifyInvoke("writeText").Arguments.Should().Equal(DataDisplay.Code);
    }

    [Fact]
    public async Task Given_A_Copy_It_Says_Copied_And_Shows_A_Check()
    {
        // Arrange
        Clipboard.Setup<bool>("writeText", DataDisplay.Code).SetResult(true);
        var cut = RenderCode();

        // Act
        await cut.CopyAsync();

        // Assert
        cut.Find(".code-block-feedback").TextContent.Should().Be("Copied");
        cut.CopyIcon().Should().Be("check");
    }

    [Fact]
    public async Task Given_Its_Time_Has_Passed_The_Feedback_Clears()
    {
        // Arrange
        Clipboard.Setup<bool>("writeText", DataDisplay.Code).SetResult(true);
        var cut = RenderCode();

        await cut.CopyAsync();

        // Act
        Time.Advance(DataDisplay.CopiedFor);
        await cut.WaitForStateAsync(() => cut.Find(".code-block-feedback").TextContent.Length == 0, Timeouts.Render);

        // Assert
        cut.CopyIcon().Should().Be("copy");
    }

    [Fact]
    public async Task Given_Its_Time_Has_Not_Passed_The_Feedback_Stays()
    {
        // Arrange
        Clipboard.Setup<bool>("writeText", DataDisplay.Code).SetResult(true);
        var cut = RenderCode();

        await cut.CopyAsync();

        // Act
        Time.Advance(DataDisplay.CopiedFor - TimeSpan.FromMilliseconds(1));

        // Assert
        cut.Find(".code-block-feedback").TextContent.Should().Be("Copied");
    }

    [Fact]
    public async Task Given_A_Second_Copy_The_Feedback_Stays_Its_Full_Time_From_That_Copy()
    {
        // Arrange
        Clipboard.Setup<bool>("writeText", DataDisplay.Code).SetResult(true);
        var cut = RenderCode();

        await cut.CopyAsync();
        Time.Advance(DataDisplay.CopiedFor / 2);

        // Act
        await cut.CopyAsync();
        Time.Advance(DataDisplay.CopiedFor * 3 / 4);

        // Assert
        cut.Find(".code-block-feedback").TextContent.Should().Be("Copied");
    }

    [Fact]
    public async Task Given_The_Browser_Refuses_It_Says_The_Copy_Failed_And_What_To_Do()
    {
        // Arrange
        Clipboard.Setup<bool>("writeText", DataDisplay.Code).SetResult(false);
        var cut = RenderCode();

        // Act
        await cut.CopyAsync();

        // Assert
        cut.Find(".code-block-feedback").TextContent.Should().Be("Copy failed. Select the code instead.");
        cut.Find(".code-block").GetAttribute("data-feedback").Should().Be("failed");
        cut.CopyIcon().Should().Be("copy");
    }

    [Fact]
    public async Task Given_The_Clipboard_Script_Fails_It_Says_The_Copy_Failed()
    {
        // Arrange
        Clipboard.Setup<bool>("writeText", DataDisplay.Code).SetException(new JSException(DataDisplay.ScriptError));
        var cut = RenderCode();

        // Act
        await cut.CopyAsync();

        // Assert
        cut.Find(".code-block-feedback").TextContent.Should().Be("Copy failed. Select the code instead.");
    }

    private IRenderedComponent<CodeBlock> RenderCode() =>
        Render<CodeBlock>(parameters => parameters.Add(code => code.Code, DataDisplay.Code));
}
