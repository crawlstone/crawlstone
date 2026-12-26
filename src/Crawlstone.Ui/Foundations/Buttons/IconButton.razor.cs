using Crawlstone.Ui.Foundations.Icons;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Crawlstone.Ui.Foundations.Buttons;

/// <summary>
/// A square button that shows only an icon; its label names the action for screen readers.
/// </summary>
public partial class IconButton
{
    [Parameter, EditorRequired]
    public IconName Icon { get; set; }

    /// <summary>
    /// The action and its target, as a visible label would say it ("Close dialog", not "X").
    /// </summary>
    [Parameter, EditorRequired]
    public string Label { get; set; } = "";

    [Parameter]
    public ButtonVariant Variant { get; set; } = ButtonVariant.Ghost;

    [Parameter]
    public ButtonSize Size { get; set; } = ButtonSize.Default;

    [Parameter]
    public ButtonType Type { get; set; } = ButtonType.Button;

    [Parameter]
    public bool Disabled { get; set; }

    [Parameter]
    public bool Loading { get; set; }

    [Parameter]
    public string? Href { get; set; }

    /// <summary>
    /// Makes it a toggle: true or false sets <c>aria-pressed</c>, null leaves a plain button.
    /// </summary>
    [Parameter]
    public bool? Pressed { get; set; }

    /// <summary>
    /// Every press counts, see <see cref="Button.Repeats"/>.
    /// </summary>
    [Parameter]
    public bool Repeats { get; set; }

    [Parameter]
    public EventCallback<MouseEventArgs> OnClick { get; set; }

    private string? PressedValue =>
        Pressed switch
        {
            true => "true",
            false => "false",
            null => null
        };
}
