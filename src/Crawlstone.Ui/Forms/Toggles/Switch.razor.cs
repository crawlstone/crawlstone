using System.Linq.Expressions;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Ui.Forms.Toggles;

/// <summary>
/// A setting that is on or off and takes effect at once, unlike a checkbox that waits for a submit.
/// Further attributes land on the <c>role="switch"</c> button, the class on its wrapper.
/// </summary>
public partial class Switch
{
    [Parameter]
    public bool Checked { get; set; }

    [Parameter]
    public EventCallback<bool> CheckedChanged { get; set; }

    /// <summary>
    /// The bound field, which <c>@bind-Checked</c> sets, so a cascading EditContext validates it.
    /// </summary>
    [Parameter]
    public Expression<Func<bool>>? CheckedExpression { get; set; }

    /// <summary>
    /// The label beside the switch, the same in both states; in a FormField the field's names it.
    /// </summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    private async Task ToggleAsync()
    {
        var next = !Checked;

        Checked = next;
        await CheckedChanged.InvokeAsync(next);
        NotifyFieldChanged(CheckedExpression);
    }
}
