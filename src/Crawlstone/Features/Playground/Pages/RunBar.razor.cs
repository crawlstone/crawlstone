using Crawlstone.Engine.Features;
using Crawlstone.Features.Playground.Snippets;
using Crawlstone.Ui.DataDisplay.Code;
using Crawlstone.Ui.Foundations.Buttons;
using Crawlstone.Ui.Foundations.Icons;
using Crawlstone.Ui.Overlays.Menus;
using Crawlstone.Ui.Overlays.Toasts;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Crawlstone.Features.Playground.Pages;

/// <summary>The main field of a tab with its run, cancel and copy.</summary>
public sealed partial class RunBar
{
    private const string Curl = "cURL";

    private const string CSharp = "C#";

    private Button? _start;

    private (string Name, string? Code) _uncopied = (Curl, null);

    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    [Inject]
    private ToastService Toasts { get; set; } = null!;

    [Parameter, EditorRequired]
    public string Label { get; set; } = "";

    [Parameter, EditorRequired]
    public string Verb { get; set; } = "";

    [Parameter]
    public string? Placeholder { get; set; }

    [Parameter, EditorRequired]
    public int MaxLength { get; set; }

    [Parameter, EditorRequired]
    public string Value { get; set; } = "";

    [Parameter]
    public EventCallback<string> ValueChanged { get; set; }

    [Parameter]
    public string? Error { get; set; }

    [Parameter]
    public bool IsRunning { get; set; }

    [Parameter, EditorRequired]
    public EventCallback OnStart { get; set; }

    [Parameter, EditorRequired]
    public EventCallback OnCancel { get; set; }

    /// <summary>The request as code, or null when it isn't one yet, which the tab then shows at its fields.</summary>
    [Parameter, EditorRequired]
    public Func<RequestSnippet?> Snippet { get; set; } = null!;

    private IReadOnlyList<DropdownMenuEntry> Copies =>
    [
        new DropdownMenuItem(
            $"Copy as {Curl}", IconName.Terminal,
            OnSelect: EventCallback.Factory.Create(this, () => CopyAsync(Curl, snippet => snippet.Curl))),

        new DropdownMenuItem(
            $"Copy as {CSharp}", IconName.Code,
            OnSelect: EventCallback.Factory.Create(this, () => CopyAsync(CSharp, snippet => snippet.CSharp)))
    ];

    // A run outlives a change of tab, and "Try again" starts one too: neither passes this form
    private Task StartAsync() =>
        IsRunning
            ? Task.CompletedTask
            : OnStart.InvokeAsync();

    // The cancel button goes with the run, so the focus goes where the next one starts
    private async Task CancelAsync()
    {
        await OnCancel.InvokeAsync();
        if (_start is not null) await _start.FocusAsync();
    }

    private async Task CopyAsync(string name, Func<RequestSnippet, string> codeOf)
    {
        if (Snippet() is not { } snippet) return;

        var code = codeOf(snippet);
        await using var clipboard = new ClipboardModule(JS);
        var copied = await clipboard.WriteTextAsync(code);

        if (copied) Toasts.Show($"Copied as {name}", "Put one of your API keys in place of the placeholder.");
        else _uncopied = (name, code);
    }

    private void OnDialogChanged(bool open)
    {
        if (!open) _uncopied = _uncopied with { Code = null };
    }
}
