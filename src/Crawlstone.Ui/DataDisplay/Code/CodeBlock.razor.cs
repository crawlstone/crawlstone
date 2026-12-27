using Crawlstone.Ui.Foundations.Icons;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Crawlstone.Ui.DataDisplay.Code;

/// <summary>
/// Code in JetBrains Mono with line numbers and a button that copies it, colored by its syntax.
/// </summary>
public partial class CodeBlock : IAsyncDisposable
{
    // shadcn/ui's copy button shows its check for two seconds
    private static readonly TimeSpan FeedbackDuration = TimeSpan.FromSeconds(2);

    private ITimer? _feedbackTimer;

    private CopyFeedback _feedback;

    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    [Inject]
    private TimeProvider Time { get; set; } = null!;

    [Parameter, EditorRequired]
    public string Code { get; set; } = "";

    /// <summary>
    /// The language or file name shown above the code ("C#", "letter.html").
    /// </summary>
    [Parameter]
    public string? Language { get; set; }

    /// <summary>
    /// The language the code is colored in, none by default.
    /// </summary>
    [Parameter]
    public CodeSyntax Syntax { get; set; }

    [Parameter]
    public bool LineNumbers { get; set; } = true;

    /// <summary>
    /// Breaks a line wider than the block instead of scrolling it, for code that reads either way.
    /// </summary>
    [Parameter]
    public bool Wrap { get; set; }

    private IEnumerable<(int? Number, IReadOnlyList<CodeToken> Tokens)> NumberedLines =>
        CodeHighlighter
            .LinesOf(Code, Syntax)
            .Select((tokens, index) => ((int?)index + 1, tokens));

    private ClipboardModule Clipboard => field ??= new(JS);

    private IconName CopyIcon =>
        _feedback == CopyFeedback.Copied
            ? IconName.Check
            : IconName.Copy;

    // Beside bare code only a failed copy is written out; the check on the button says that one worked
    private string FeedbackClass =>
        Language is null && _feedback != CopyFeedback.Failed
            ? "code-block-feedback sr-only"
            : "code-block-feedback";

    private string? FeedbackText =>
        _feedback switch
        {
            CopyFeedback.Copied => "Copied",
            CopyFeedback.Failed => "Copy failed. Select the code instead.",
            _ => null
        };

    private async Task CopyAsync()
    {
        var copied = await Clipboard.WriteTextAsync(Code);
        var feedback = copied
            ? CopyFeedback.Copied
            : CopyFeedback.Failed;

        ShowFeedback(feedback);
    }

    // A second copy restarts the time, so the feedback always stays for its full two seconds
    private void ShowFeedback(CopyFeedback feedback)
    {
        _feedback = feedback;
        _feedbackTimer?.Dispose();
        _feedbackTimer = Time.CreateTimer(HideFeedback, state: null, FeedbackDuration, Timeout.InfiniteTimeSpan);
    }

    // A timer callback returns nothing, so the render it starts runs on without it
    private void HideFeedback(object? state) => _ = InvokeAsync(ClearFeedback);

    private void ClearFeedback()
    {
        _feedback = CopyFeedback.None;
        StateHasChanged();
    }

    public async ValueTask DisposeAsync()
    {
        _feedbackTimer?.Dispose();
        await Clipboard.DisposeAsync();
    }
}
