using Crawlstone.Common.Secrets;
using Crawlstone.Ui.DataDisplay.Code;
using Crawlstone.Ui.Foundations.Buttons;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Crawlstone.Components.Secrets;

/// <summary>
/// The secret of a <see cref="SecretDialog"/>, its copy button, and one line below that says what to do next, what
/// became of the copy, or what holds the person here.
/// </summary>
public sealed partial class OneTimeSecret : IAsyncDisposable
{
    /// <summary>The button that puts a copied secret away, which the notes name.</summary>
    public const string Stored = "I have stored it";

    private Button? _copy;

    // Null before a copy, then whether the last one worked
    private bool? _copied;

    private ClipboardModule? _clipboard;

    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    [Parameter, EditorRequired]
    public SecretKeeper Keeper { get; set; } = null!;

    [Parameter, EditorRequired]
    public string Label { get; set; } = "";

    [Parameter, EditorRequired]
    public string Noun { get; set; } = "";

    [Parameter]
    public string? Replaced { get; set; }

    [Parameter]
    public string? Hooks { get; set; }

    private string Status =>
        _copied switch
        {
            true => "Copied",
            false => $"Copy failed. Select the {Noun} and copy it instead.",
            _ => $"Copy the {Noun}, then choose \"{Stored}\"."
        };

    private string? Warning =>
        Replaced ?? (Keeper.IsHeldBack ? HoldNote : null);

    private string HoldNote =>
        _copied switch
        {
            true => $"Choose \"{Stored}\" to close this.",
            false => $"Select the {Noun} and copy it, then choose \"{Stored}\".",
            _ => $"Copy the {Noun}, then choose \"{Stored}\"."
        };

    /// <summary>Moves focus to the copy button.</summary>
    public ValueTask FocusAsync() => _copy?.FocusAsync() ?? ValueTask.CompletedTask;

    // The button that made the secret is gone, so focus goes to what has to happen next
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender) await FocusAsync();
    }

    private async Task CopyAsync()
    {
        if (Keeper.Secret is not { } secret) return;

        _clipboard ??= new ClipboardModule(JS);
        _copied = await _clipboard.WriteTextAsync(secret);
        Keeper.CopyTried();
    }

    private void CopiedByHand()
    {
        _copied = true;
        Keeper.CopyTried();
    }

    private string Part(string part) => Classes("one-time-secret", Hooks, part);

    private static string Classes(string name, string? hooks, string? part = null)
    {
        var names = $"{name} {hooks}".Split(' ', StringSplitOptions.RemoveEmptyEntries);

        return part is null
            ? string.Join(' ', names)
            : string.Join(' ', names.Select(each => $"{each}-{part}"));
    }

    public async ValueTask DisposeAsync()
    {
        if (_clipboard is not null) await _clipboard.DisposeAsync();
    }
}
