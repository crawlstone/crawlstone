using System.Linq.Expressions;
using Crawlstone.Ui.Foundations.Icons;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Ui.Forms.Toggles;

/// <summary>
/// A box that is checked, unchecked or mixed, for one choice a person turns on or off.
/// Further attributes land on the <c>role="checkbox"</c> button, the class on its wrapper.
/// </summary>
public partial class Checkbox
{
    /// <summary>
    /// Checked, unchecked, or null for mixed: some of the choices it stands for are checked.
    /// </summary>
    [Parameter]
    public bool? Checked { get; set; } = false;

    [Parameter]
    public EventCallback<bool?> CheckedChanged { get; set; }

    /// <summary>
    /// The bound field, which <c>@bind-Checked</c> sets, so a cascading EditContext validates it.
    /// </summary>
    [Parameter]
    public Expression<Func<bool?>>? CheckedExpression { get; set; }

    /// <summary>
    /// The label beside the box; inside a FormField the field's label names it instead.
    /// </summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    private string CheckedValue =>
        Checked switch
        {
            true => "true",
            false => "false",
            null => "mixed"
        };

    private IconName? Mark =>
        Checked switch
        {
            true => IconName.Check,
            false => null,
            null => IconName.Minus
        };

    // A mixed box turns checked, as the tri-state checkbox of the WAI-ARIA APG does
    private async Task ToggleAsync()
    {
        var next = Checked is not true;

        Checked = next;
        await CheckedChanged.InvokeAsync(next);
        NotifyFieldChanged(CheckedExpression);
    }
}
