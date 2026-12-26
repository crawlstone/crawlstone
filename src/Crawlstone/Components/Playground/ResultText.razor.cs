using System.Text;
using Crawlstone.Engine.Features;
using Crawlstone.Playground.Formats;
using Crawlstone.Playground.Results;
using Crawlstone.Ui.DataDisplay.Code;
using Crawlstone.Ui.Overlays.Toasts;
using Crawlstone.Ui.Primitives;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Crawlstone.Components.Playground;

/// <summary>A text of a result: its first part on the page, all of it through "Copy" and "Download".</summary>
public sealed partial class ResultText : IAsyncDisposable
{
    public const string ModulePath = "./Components/Playground/ResultText.razor.js";

    // Copied over the circuit in one message, which nothing else on the page overtakes
    private const int MaxCopied = 1_000_000;

    private JsModule? _module;

    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    [Inject]
    private ToastService Toasts { get; set; } = null!;

    [Parameter, EditorRequired]
    public string Text { get; set; } = "";

    /// <summary>What the text is, for screen readers ("Markdown").</summary>
    [Parameter, EditorRequired]
    public string Label { get; set; } = "";

    [Parameter, EditorRequired]
    public string FileName { get; set; } = "";

    /// <summary>
    /// The text's first part as HTML of Crawlstone's own making (`SafeMarkdown`), shown in its place.
    /// </summary>
    [Parameter]
    public string? Rendered { get; set; }

    /// <summary>What else can be done with the text, before "Copy".</summary>
    [Parameter]
    public RenderFragment? Actions { get; set; }

    private string Shown => ShownText.Of(Text);

    private bool CanCopy => Text.Length <= MaxCopied;

    private string Size =>
        ShownText.IsCut(Text)
            ? $"The first {PlaygroundWords.SizeOf(ShownText.MaxLength)} of {PlaygroundWords.SizeOf(Text.Length)}. "
              + "Download it for the rest."
            : PlaygroundWords.SizeOf(Text.Length);

    private async Task CopyAsync()
    {
        await using var clipboard = new ClipboardModule(JS);
        var copied = await clipboard.WriteTextAsync(Text);

        if (copied) Toasts.Show($"{Label} copied");
        else Toasts.Show("The browser refused to copy", "Download the file instead.", Tone.Danger);
    }

    // As a stream in small pieces, so the page still answers while megabytes are on their way
    private async Task DownloadAsync()
    {
        _module ??= new JsModule(JS, ModulePath);
        using var content = new MemoryStream(Encoding.UTF8.GetBytes(Text));
        using var reference = new DotNetStreamReference(content);

        var saved = await _module.InvokeVoidAsync("save", FileName, reference);
        if (!saved) Toasts.Show("The file couldn't be downloaded", "Try again.", Tone.Danger);
    }

    public async ValueTask DisposeAsync()
    {
        if (_module is not null) await _module.DisposeAsync();
    }
}
