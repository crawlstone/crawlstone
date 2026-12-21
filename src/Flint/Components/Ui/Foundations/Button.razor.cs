using Flint.Components.Ui.Primitives;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Flint.Components.Ui.Foundations;

/// <summary>A button, or a link that looks like one when it has an <see cref="Href"/>.</summary>
public partial class Button
{
    private ElementReference _element;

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

    /// <summary>Renders a link to this address instead of a button element.</summary>
    [Parameter]
    public string? Href { get; set; }

    [Parameter]
    public EventCallback<MouseEventArgs> OnClick { get; set; }

    private bool IsInert => Disabled || Loading;

    /// <summary>Moves focus to the button or link; before its first render it does nothing.</summary>
    public ValueTask FocusAsync() => _element.FocusIfRenderedAsync();

    private async Task HandleClickAsync(MouseEventArgs args)
    {
        if (IsInert) return;

        await OnClick.InvokeAsync(args);
    }
}
