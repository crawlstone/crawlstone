using Crawlstone.Ui.Overlays.Toasts;
using Crawlstone.Ui.Primitives;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace Crawlstone.Ui.Overlays.Dialogs;

/// <summary>
/// What <see cref="Dialog"/> and <see cref="Sheet"/> share: a <c>dialog</c> element opened modally while
/// <see cref="Open"/> is true, named by its title and described by its description. Escape and the close button close
/// it in the browser, which raises <see cref="OpenChanged"/>; focus returns to the opener natively. While it is open
/// and the page has a <see cref="ToastRegion"/>, toasts show in a region inside it: Chromium makes a popover above a
/// modal dialog inert, so toasts there could be neither hovered nor dismissed.
/// </summary>
public abstract class ModalBase : UiComponentBase, IAsyncDisposable
{
    // What the browser shows, which lags behind Open until the dialog has opened or closed
    private bool _shown;

    private protected ModalBase(string idPrefix)
    {
        DialogId = ElementIds.Next(idPrefix);
        TitleId = $"{DialogId}-title";
        DescriptionId = $"{DialogId}-description";
    }

    [Inject]
    private protected IJSRuntime JS { get; set; } = null!;

    // ToastService is only there once AddUi() ran, so it is looked up instead of injected
    [Inject]
    private IServiceProvider Services { get; set; } = null!;

    [Parameter]
    public bool Open { get; set; }

    [Parameter]
    public EventCallback<bool> OpenChanged { get; set; }

    /// <summary>Raised once the browser shows the dialog, after <see cref="Open"/> turned true.</summary>
    [Parameter]
    public EventCallback OnOpened { get; set; }

    /// <summary>
    /// Raised once the browser closed the dialog, however it closed, false <see cref="Open"/> included, with focus back
    /// on what had it before; a page that moves focus elsewhere after a close does it here.
    /// </summary>
    [Parameter]
    public EventCallback OnClosed { get; set; }

    /// <summary>What the dialog is about, in a few words; its accessible name.</summary>
    [Parameter, EditorRequired]
    public string Title { get; set; } = "";

    /// <summary>
    /// One sentence under the title, read as the dialog's description; a confirm names the effect here.
    /// </summary>
    [Parameter]
    public string? Description { get; set; }

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>The actions, at the end of the dialog: a cancel button first, the confirming one last.</summary>
    [Parameter]
    public RenderFragment? Footer { get; set; }

    protected string DialogId { get; }

    protected string TitleId { get; }

    protected string DescriptionId { get; }

    protected string? DescribedBy =>
        Description is null
            ? null
            : DescriptionId;

    protected ElementReference Element { get; set; }

    // A closed dialog renders no content; it stays while the browser still shows the dialog, which never closes empty
    protected bool IsRendered => Open || _shown;

    protected string State =>
        IsRendered
            ? "open"
            : "closed";

    /// <summary>The region the dialog's markup places inside it, rendered while the browser shows the dialog.</summary>
    protected RenderFragment ToastHost =>
        builder =>
        {
            if (!HostsToasts) return;

            builder.OpenComponent<ToastRegion>(0);
            builder.CloseComponent();
        };

    // Rendered after showModal, so the region's popover goes into the top layer above the dialog
    private bool HostsToasts => _shown && Services.GetService<ToastService>() is { HasRegion: true };

    private OverlayModule Overlay => field ??= new(JS);

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (Open == _shown) return;

        _shown = Open;
        if (Open)
        {
            await Overlay.ShowModalAsync(Element);
            await OnOpened.InvokeAsync();

            // Renders again with the toast region, now that the dialog is in the top layer
            if (HostsToasts) StateHasChanged();
            return;
        }

        await Overlay.CloseAsync(Element);

        // Renders again without the content the dialog kept until the browser closed it
        StateHasChanged();
    }

    // The dialog's close event, after Escape, the close button, a false Open or CloseDialogAsync
    protected async Task OnCloseEventAsync()
    {
        await OnClosedAsync();
        await OnClosed.InvokeAsync();
    }

    // Blazor renders again after it
    protected async Task OnClosedAsync()
    {
        _shown = false;
        if (!Open) return;

        Open = false;
        await OpenChanged.InvokeAsync(false);
    }

    // Closes it now, so focus is back on the opener before the caller goes on; the close event after it changes nothing
    protected async Task CloseDialogAsync()
    {
        await Overlay.CloseAsync(Element);
        await OnClosedAsync();

        StateHasChanged();
    }

    public virtual ValueTask DisposeAsync() => Overlay.DisposeAsync();
}
