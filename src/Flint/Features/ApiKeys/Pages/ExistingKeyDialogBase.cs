using Flint.Components.Secrets;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Flint.Features.ApiKeys.Pages;

/// <summary>
/// A dialog about one key. The page hands it the key as it is now, so what changed elsewhere while it was open is told
/// without touching what was typed.
/// </summary>
public abstract class ExistingKeyDialogBase : KeyDialogBase
{
    // What the browser was last asked about
    private ApiKey _asked = null!;

    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    private BrowserEcho Browser => field ??= new(JS);

    /// <summary>The key as the list holds it now.</summary>
    [Parameter, EditorRequired]
    public ApiKey Key { get; set; } = null!;

    /// <summary>The key as it was when the dialog opened.</summary>
    protected ApiKey Opened { get; private set; } = null!;

    /// <summary>Raised after a refusal, which mostly means that the list is behind.</summary>
    [Parameter]
    public EventCallback OnRefused { get; set; }

    /// <summary>
    /// The key as the browser has shown it for certain, which is what a click is about: over a slow line one arrives
    /// that was sent before the news.
    /// </summary>
    protected ApiKey Seen { get; private set; } = null!;

    protected string? RotatedNote =>
        IsOwnChangeUnderWay || Key.Hash == Opened.Hash
            ? null
            : "Someone rotated this key in the meantime.";

    protected bool IsRevokedMeanwhile => !IsOwnChangeUnderWay && Key.RevokedAt is not null && Opened.RevokedAt is null;

    // The list may show this dialog's own change before the change has answered: that is no news of somebody else
    protected bool IsOwnChangeUnderWay => !IsOpen || (IsBusy && Issued is null);

    protected override void OnInitialized() => Opened = Seen = _asked = Key;

    protected override Task RefusedAsync() => OnRefused.InvokeAsync();

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);
        if (_asked == Key) return;

        // Both sides keep their order, so every click sent before the browser showed this key is here with its answer
        var shown = _asked = Key;
        if (await Browser.AnswersAsync())
            Seen = shown;
        else if (_asked == shown)
            _asked = Seen;
    }
}
