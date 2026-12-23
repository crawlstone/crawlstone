using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Crawlstone.Components.Ui.Overlays;

/// <summary>
/// The page's corner for the toasts <see cref="ToastService"/> puts up, newest at the bottom, three at most: a region
/// named "Notifications" around a polite live list, in a manual popover that shows from the first render on. While the
/// pointer or focus is on it, the toasts' time stands still. Place one in the app's layout; an open modal dialog adds
/// one of its own, which shows the toasts while it is open.
/// </summary>
public partial class ToastRegion : IAsyncDisposable
{
    // Sonner stacks three; older ones wait behind them and come back when a newer one leaves
    private const int VisibleCount = 3;

    private ElementReference _region;

    // The toasts the last render shows, which a change from the service replaces
    private IReadOnlyList<ToastMessage> _toasts = [];

    // A first toast after none goes up above whatever reached the top layer meanwhile, such as a popover
    private bool _raise;

    private bool _hovered;

    private bool _focused;

    // A dismissed toast's button held focus, which the render that removes it leaves on the body
    private bool _returnFocus;

    [Inject]
    private ToastService Toasts { get; set; } = null!;

    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    // Only the region that came last shows the toasts, see ToastService.Shows
    private IEnumerable<ToastMessage> Visible =>
        Toasts.Shows(this)
            ? _toasts.TakeLast(VisibleCount)
            : [];

    private bool IsPaused => _hovered || _focused;

    private OverlayModule Overlay => field ??= new(JS);

    protected override void OnInitialized()
    {
        _toasts = Toasts.Toasts;
        Toasts.Changed += OnToastsChanged;
        Toasts.Attach(this);
    }

    // The region stays up from the first render on, so the live list exists before the first toast enters it
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender) await ShowAsync();
        if (_returnFocus) await ReturnFocusAsync();
        if (!_raise) return;

        _raise = false;
        await RaiseAsync();
    }

    private async Task ShowAsync()
    {
        await Overlay.ShowPopoverAsync(_region);
        await Overlay.TrackFocusOriginAsync(_region);
    }

    private async Task ReturnFocusAsync()
    {
        _returnFocus = false;
        await Overlay.ReturnFocusAsync(_region);
    }

    // Shown again, the popover is the newest in the top layer; a modal dialog leaves it visible but inert
    private async Task RaiseAsync()
    {
        await Overlay.HidePopoverAsync(_region);
        await Overlay.ShowPopoverAsync(_region);
    }

    // The service raises its change on whatever thread its timer ran, so the render goes through the dispatcher
    private void OnToastsChanged() => _ = InvokeAsync(Refresh);

    // A region that starts to show toasts, its first or ones a closed dialog's region showed, goes up again
    private void Refresh()
    {
        var showedNone = !Visible.Any();
        _toasts = Toasts.Toasts;
        _raise = showedNone && Visible.Any();

        if (_toasts.Count == 0) ForgetPointerAndFocus();
        StateHasChanged();
    }

    // Removing the last toast fires no pointerleave or focusout, so an empty region lets go of both itself
    private void ForgetPointerAndFocus()
    {
        _hovered = false;
        _focused = false;
        UpdatePause();
    }

    // Its button held focus and is gone with it, which fires no focusout; focus goes back to where it came from
    private void Dismiss(ToastMessage toast)
    {
        _focused = false;
        _returnFocus = true;
        UpdatePause();

        Toasts.Dismiss(toast);
    }

    private void OnPointerEnter()
    {
        _hovered = true;
        UpdatePause();
    }

    private void OnPointerLeave()
    {
        _hovered = false;
        UpdatePause();
    }

    private void OnFocusIn()
    {
        _focused = true;
        UpdatePause();
    }

    private void OnFocusOut()
    {
        _focused = false;
        UpdatePause();
    }

    private void UpdatePause()
    {
        if (IsPaused) Toasts.Pause();
        else Toasts.Resume();
    }

    // A region that leaves while paused would hold every later toast up for good
    public async ValueTask DisposeAsync()
    {
        Toasts.Changed -= OnToastsChanged;
        Toasts.Detach(this);
        Toasts.Resume();
        await Overlay.DisposeAsync();
    }
}
