using Crawlstone.Ui.Primitives;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace Crawlstone.Ui.Overlays.Popovers;

/// <summary>
/// A short hint beside its trigger, shown on hover and keyboard focus after <c>--tooltip-delay</c>.
/// Escape hides it wherever focus is, and the trigger is described by the hint.
/// </summary>
public partial class Tooltip : IAsyncDisposable
{
    private readonly string _id = ElementIds.Next("tooltip");

    // Escape hid the hint; it shows again once the pointer or focus has left and come back
    private bool _dismissed;

    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    /// <summary>
    /// The hint, a few words that add to what the trigger says.
    /// </summary>
    [Parameter, EditorRequired]
    public string Text { get; set; } = "";

    /// <summary>
    /// The side of the trigger the hint shows on; it flips to the other side where it does not fit.
    /// </summary>
    [Parameter]
    public TooltipSide Side { get; set; } = TooltipSide.Top;

    /// <summary>
    /// Shows the hint without hover or focus, for a hint the page points at.
    /// </summary>
    [Parameter]
    public bool Open { get; set; }

    /// <summary>
    /// Leaves out the hint while the trigger says it itself.
    /// </summary>
    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>
    /// The trigger, given the attribute that makes the hint its description, which it spreads on its focusable element.
    /// Written as <c>&lt;IconButton @attributes="context"&gt;</c>.
    /// </summary>
    [Parameter, EditorRequired]
    public RenderFragment<IReadOnlyDictionary<string, object>>? ChildContent { get; set; }

    private IReadOnlyDictionary<string, object> TriggerAttributes =>
        new Dictionary<string, object>
        {
            ["aria-describedby"] = _id
        };

    // The root wraps the trigger and is the hint's anchor; a dashed name per instance keeps anchors apart
    private string AnchorStyle => $"anchor-name: --{_id}";

    private string PositionStyle => $"position-anchor: --{_id}";

    private OverlayModule Overlay => field ??= new(JS);

    // Escape from the focused trigger is Blazor's; a hint the pointer shows hears it through one page-wide listener
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender) await Overlay.DismissTooltipsOnEscapeAsync();
    }

    private void OnKeyDown(KeyboardEventArgs args)
    {
        if (args.Key == "Escape") _dismissed = true;
    }

    private void Reset() => _dismissed = false;

    public ValueTask DisposeAsync() => Overlay.DisposeAsync();
}
