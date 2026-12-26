using Crawlstone.Ui.Overlays.Menus;
using Crawlstone.Ui.Primitives;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Crawlstone.Ui.Overlays.Popovers;

/// <summary>
/// What <see cref="Popover"/> and <see cref="DropdownMenu"/> share: a popup in the top layer, anchored to its trigger.
/// The trigger opens and closes it, and an outside click or Escape closes it.
/// Each such change raises <see cref="OpenChanged"/>.
/// Setting <see cref="Open"/> from code shows or hides it.
/// </summary>
public abstract class PopoverBase : UiComponentBase, IAsyncDisposable
{
    // What the browser shows, which differs from Open until a change in either has reached the other
    private bool _shown;

    // Counts the changes of _shown, so a show or hide that returns after a newer change knows it is stale
    private int _changes;

    private protected PopoverBase(string idPrefix)
    {
        PopupId = ElementIds.Next(idPrefix);
        TriggerId = $"{PopupId}-trigger";
    }

    [Inject]
    private protected IJSRuntime JS { get; set; } = null!;

    /// <summary>
    /// The control that opens the popup, given the attributes that connect the two, which it spreads on its element.
    /// Written as <c>&lt;Button @attributes="context"&gt;</c>.
    /// </summary>
    [Parameter, EditorRequired]
    public RenderFragment<IReadOnlyDictionary<string, object>>? Trigger { get; set; }

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    [Parameter]
    public bool Open { get; set; }

    [Parameter]
    public EventCallback<bool> OpenChanged { get; set; }

    /// <summary>
    /// Raised once the browser shows the popup, whether its trigger, code or a key opened it.
    /// </summary>
    [Parameter]
    public EventCallback OnOpened { get; set; }

    /// <summary>
    /// The side of the trigger the popup opens on; it flips to the other side where it does not fit.
    /// </summary>
    [Parameter]
    public PopoverSide Side { get; set; } = PopoverSide.Bottom;

    /// <summary>
    /// How the popup lines up with the trigger along that side.
    /// </summary>
    [Parameter]
    public PopoverAlign Align { get; set; } = PopoverAlign.Center;

    protected string PopupId { get; }

    protected string TriggerId { get; }

    protected ElementReference Popup { get; set; }

    /// <summary>
    /// The kind of popup the trigger announces: <c>dialog</c> or <c>menu</c>.
    /// </summary>
    protected abstract string PopupRole { get; }

    protected IReadOnlyDictionary<string, object> TriggerAttributes =>
        new Dictionary<string, object>
        {
            ["id"] = TriggerId,
            ["popovertarget"] = PopupId,
            ["aria-haspopup"] = PopupRole,
            ["aria-expanded"] = Expanded,
            ["aria-controls"] = PopupId
        };

    // The root wraps the trigger and is the popup's anchor; a dashed name per instance keeps anchors apart
    protected string AnchorStyle => $"anchor-name: --{PopupId}";

    protected string PositionStyle =>
        $"position-anchor: --{PopupId}; position-area: {PositionArea}; position-try-fallbacks: {Fallbacks}";

    protected string State =>
        Open
            ? "open"
            : "closed";

    private string Expanded =>
        Open
            ? "true"
            : "false";

    // The side's row or column of the grid around the anchor, spanning so the popup lines up with the trigger
    private string PositionArea => $"{SideArea} {AlignedSpan}";

    private string SideArea =>
        Side switch
        {
            PopoverSide.Top => "block-start",
            PopoverSide.Right => "inline-end",
            PopoverSide.Bottom => "block-end",
            _ => "inline-start"
        };

    private bool IsAlongBlock => Side is PopoverSide.Top or PopoverSide.Bottom;

    private string AlignedSpan =>
        (Align, IsAlongBlock) switch
        {
            (PopoverAlign.Start, true) => "span-inline-end",
            (PopoverAlign.End, true) => "span-inline-start",
            (PopoverAlign.Start, false) => "span-block-end",
            (PopoverAlign.End, false) => "span-block-start",
            _ => "span-all"
        };

    // A popup that does not fit flips to the other side first, then to the other alignment
    private string Fallbacks =>
        IsAlongBlock
            ? "flip-block, flip-inline, flip-block flip-inline"
            : "flip-inline, flip-block, flip-inline flip-block";

    private OverlayModule Overlay => field ??= new(JS);

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (Open == _shown) return;

        var open = Open;
        var change = RecordShown(open);
        if (open) await Overlay.ShowPopoverAsync(Popup);
        else await Overlay.HidePopoverAsync(Popup);

        // A close or a new open while the browser was busy has run its own steps already, which these would undo
        if (change != _changes) return;

        await AfterToggleAsync(open);
    }

    /// <summary>
    /// Runs after the popup opened or closed, by the browser or by this component.
    /// </summary>
    protected virtual Task OnPopupToggledAsync(bool open) => Task.CompletedTask;

    /// <summary>
    /// Moves focus into the open popup, to its first control or else the popup itself.
    /// </summary>
    protected Task FocusInsidePopupAsync() => Overlay.FocusInsideAsync(Popup);

    /// <summary>
    /// Lets the arrows on the trigger inside this element open the popup in the browser, at once.
    /// </summary>
    protected Task OpenOnArrowsAsync(ElementReference root) => Overlay.OpenOnArrowsAsync(root, Popup);

    /// <summary>
    /// Closes the popup once focus moves to an element outside it.
    /// </summary>
    protected Task CloseOnFocusOutAsync() => Overlay.CloseOnFocusOutAsync(Popup);

    // The toggle event carries no state, so the browser is asked; when it cannot answer, the state stays as it is
    protected async Task OnToggledAsync()
    {
        var changes = _changes;
        var asked = await Overlay.IsPopoverOpenAsync(Popup);

        // Closed meanwhile, as by a click on an entry: the answer is old, and the close raises an event of its own
        if (changes != _changes || asked is not { } open || open == _shown) return;

        var changed = TakeState(open);
        if (changed) await OpenChanged.InvokeAsync(open);
        await AfterToggleAsync(open);
    }

    // Asks for the popup from inside the component, as a key on the trigger does; the render that follows shows it
    protected async Task OpenPopupAsync()
    {
        if (Open) return;

        Open = true;
        await OpenChanged.InvokeAsync(true);
        StateHasChanged();
    }

    // Hides the popup at once, so focus is back on the trigger before the caller goes on
    protected async Task ClosePopupAsync()
    {
        var changed = TakeState(false);
        await Overlay.HidePopoverAsync(Popup);
        if (changed) await OpenChanged.InvokeAsync(false);
        await AfterToggleAsync(false);

        StateHasChanged();
    }

    // Both change before anything awaits: a render in between that found them apart would toggle the popup again
    private bool TakeState(bool open)
    {
        var changed = Open != open;
        Open = open;
        RecordShown(open);

        return changed;
    }

    private int RecordShown(bool open)
    {
        _shown = open;
        return ++_changes;
    }

    // Callers raise OpenChanged before this, so a parent's render from OnOpened passes the new Open, not the old one
    private async Task AfterToggleAsync(bool open)
    {
        await OnPopupToggledAsync(open);

        // A key the popup took as it opened may have closed it again
        if (open && _shown) await OnOpened.InvokeAsync();
    }

    public virtual ValueTask DisposeAsync() => Overlay.DisposeAsync();
}
