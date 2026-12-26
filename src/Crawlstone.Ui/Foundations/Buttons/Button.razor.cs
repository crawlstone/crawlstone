using Crawlstone.Ui.Primitives;
using Crawlstone.Ui.Primitives.Focus;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Crawlstone.Ui.Foundations.Buttons;

/// <summary>
/// A button, or a link that looks like one when it has an <see cref="Href"/>.
/// More presses do nothing while the action runs or before its outcome shows, unless it <see cref="Repeats"/>.
/// </summary>
public partial class Button
{
    private readonly ActionGate _gate;

    private ElementReference _element;

    public Button() => _gate = new ActionGate(StateHasChanged);

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    [Parameter]
    public ButtonVariant Variant { get; set; } = ButtonVariant.Default;

    [Parameter]
    public ButtonSize Size { get; set; } = ButtonSize.Default;

    [Parameter]
    public ButtonType Type { get; set; } = ButtonType.Button;

    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>
    /// A pending action: the button shows a spinner, stays focusable, says it is busy and ignores clicks.
    /// </summary>
    [Parameter]
    public bool Loading { get; set; }

    /// <summary>
    /// Renders a link to this address instead of a button element.
    /// </summary>
    [Parameter]
    public string? Href { get; set; }

    /// <summary>
    /// Every press counts, however quick, as for a toggle or a step up and down: nothing it does may hurt twice.
    /// </summary>
    [Parameter]
    public bool Repeats { get; set; }

    /// <summary>
    /// A submit button only tells of the press here; what it submits is the form's to do once.
    /// </summary>
    [Parameter]
    public EventCallback<MouseEventArgs> OnClick { get; set; }

    private bool IsInert => Disabled || Loading;

    // Read by wwwroot/js/presses.js, which drops the second click of a double click elsewhere
    private string? RepeatsValue =>
        Repeats
            ? "true"
            : null;

    // Its form is gated instead, and a click that carries no action needs no gate
    private bool IsGated => !Repeats && Type != ButtonType.Submit && OnClick.HasDelegate;

    /// <summary>
    /// Moves focus to the button or link; before its first render it does nothing.
    /// </summary>
    public ValueTask FocusAsync() => _element.FocusIfRenderedAsync();

    /// <summary>
    /// The button or link element, for a script that moves the focus.
    /// </summary>
    public ElementReference Element => _element;

    protected override void OnAfterRender(bool firstRender) => _gate.RenderShown();

    private Task HandleClickAsync(MouseEventArgs args)
    {
        if (IsInert) return Task.CompletedTask;
        if (!IsGated) return OnClick.InvokeAsync(args);

        // The second click of a double click, also where another button was when the first one came
        return args.Detail > 1
            ? Task.CompletedTask
            : _gate.RunAsync(() => OnClick.InvokeAsync(args));
    }

    public void Dispose() => _gate.Dispose();
}
